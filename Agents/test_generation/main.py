from anthropic import Anthropic
from rich.console import Console
from dotenv import load_dotenv
import json
import sys
from pathlib import Path
from anthropic.types import Message

from shared.repository.project_index import build_project_index
from test_generation.request_builder import prepare_context, build_request
from test_generation.response_formatter import format_response
from test_generation.test_file_writer import create_test_file

def generate_tests_for_file(
    context: str,
    client: Anthropic,
    console: Console
) -> Message:
    request = build_request(context)
    response = client.messages.create(**request)

    console.print(response.stop_reason)
    console.print(response.usage)

    if response.stop_reason != "end_turn":
        raise ValueError(
            f"Generation did not complete: {response.stop_reason}"
        )

    return response

def generate_tests(
    targets: list[dict],
    allowed_files: set[str],
    client: Anthropic,
    console: Console
):
    for target in targets:
        context = prepare_context(target, allowed_files)
        content = generate_tests_for_file(context, client, console);
        formatted_content = format_response(content)

        create_test_file(target["project"], target["source"], formatted_content)

def load_targets():
    path = Path(__file__).parent / "targets.json"

    with path.open(encoding="utf-8") as file:
        return json.load(file)

def main():
    load_dotenv()

    client = Anthropic()
    console = Console()

    allowed_files = set(build_project_index())
    targets = load_targets()

    generate_tests(targets, allowed_files, client, console);

if __name__ == "__main__":
    main()
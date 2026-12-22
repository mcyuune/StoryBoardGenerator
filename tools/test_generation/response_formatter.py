import json
from anthropic.types import Message

def format_response(response) -> str:
    text = extract_response_text(response)
    data = json.loads(text)

    test_code = data["test_code"]
    notes = data["notes"]

    comments = "\n".join(
        f"// {line}" for line in notes.splitlines()
    )

    return f"{test_code}\n\n{comments}\n"

def extract_response_text(response: Message) -> str:
    for block in response.content:
        if block.type == "text":
            return block.text

    raise ValueError("No text block found in response")

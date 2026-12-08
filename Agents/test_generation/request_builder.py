from pathlib import Path

from shared.tools.file_tools import read_file

MODEL = "claude-haiku-5-5"
MAX_TOKENS = 20000
SKILL_PATH = Path(__file__).parent / "skill.md"


def load_skill() -> str:
    return SKILL_PATH.read_text(encoding="utf-8")


def build_output_config() -> dict:
    return {
        "format": {
            "type": "json_schema",
            "schema": {
                "type": "object",
                "properties": {
                    "test_code": {
                        "type": "string",
                        "description": "Complete C# xUnit code without Markdown"
                    },
                    "notes": {
                        "type": "string",
                        "description": "Test coverage, assumptions and limitations"
                    }
                },
                "required": ["test_code", "notes"],
                "additionalProperties": False
            }
        }
    }

def build_request(context: str) -> dict:
    return {
        "model": MODEL,
        "max_tokens": MAX_TOKENS,
        "system": load_skill(),
        "messages": [
            {
                "role": "user",
                "content": context
            }
        ],
        "output_config": build_output_config()
    }


def prepare_context(target, allowed_files) -> str:
    source_path = target["source"]
    source_content = read_file(source_path, allowed_files)

    sections = [
        f"# Target source file: {source_path}\n"
        f"{source_content}"
    ]

    for path in target["context"]:
        content = read_file(path, allowed_files)

        sections.append(
            f"# Dependency file: {path}\n"
            f"{content}"
        )

    return "\n\n".join(sections)
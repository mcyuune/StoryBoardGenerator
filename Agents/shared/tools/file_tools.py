from pathlib import Path
from shared.repository.paths import resolve_path
from shared.repository.file_validation import validate_read_access


def read_file(path: str, allowed_files: set[str]) -> str:
    
    file_path = resolve_path(path)
    validate_read_access(file_path, allowed_files)

    return file_path.read_text(encoding="utf-8")

READ_FILE_TOOL = {
    "name": "read_file",
    "description": "Read the content of a C# source file in the repository.",
    "input_schema": {
        "type": "object",
        "properties": {
            "path": {
                "type": "string",
                "description": "File path relative to the repository root"
            }
        },
        "required": ["path"]
    }
}
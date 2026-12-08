from pathlib import Path
from shared.repository.paths import REPO_ROOT, get_relative_path


def validate_read_access(
    path: Path,
    allowed_files: set[str]
) -> None:

    if not path.is_relative_to(REPO_ROOT):
        raise ValueError("Access outside repository is forbidden")

    if get_relative_path(path) not in allowed_files:
        raise ValueError("File is not allowed")
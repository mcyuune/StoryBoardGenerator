import subprocess
from pathlib import Path

from shared.repository.paths import REPO_ROOT, get_relative_path


def list_uncommitted_changes(directory: Path) -> list[str]:
    """Return git status lines for modified, deleted and untracked files."""
    result = subprocess.run(
        [
            "git", "status", "--porcelain", "--untracked-files=all",
            "--", get_relative_path(directory)
        ],
        cwd=REPO_ROOT,
        capture_output=True,
        text=True,
        check=True
    )

    return result.stdout.splitlines()

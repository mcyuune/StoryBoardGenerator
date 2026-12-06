from pathlib import Path
from shared.repository.paths import REPO_ROOT

EXCLUDED_DIRS = {
    "bin",
    "obj",
    ".git",
    ".venv",
    "node_modules"
}


def build_project_index() -> list[str]:
    files = []

    for file_path in REPO_ROOT.rglob("*.cs"):
        relative_path = file_path.relative_to(REPO_ROOT)

        if any(part in EXCLUDED_DIRS
               for part in relative_path.parts):
            continue

        files.append(relative_path.as_posix())

    return sorted(files)


if __name__ == "__main__":
    for path in build_project_index():
        print(path)
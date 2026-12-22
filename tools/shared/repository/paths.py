from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[3]

def resolve_path(path: str | Path) -> Path:
    return (REPO_ROOT / path).resolve()


def get_relative_path(path: Path) -> str:
    return path.relative_to(REPO_ROOT).as_posix()
from pathlib import Path
from rich.console import Console
from shared.repository.paths import REPO_ROOT

console = Console()

APPROVED_TEST_PROJECTS = {"StoryBoardGenerator.Tests"}

def create_test_file(
    project: str,
    file: str,
    content: str
) -> Path:

    test_project = f"{project}.Tests"
    test_file_name = f"{Path(file).stem}Tests.cs"

    if test_project not in APPROVED_TEST_PROJECTS:
        raise ValueError("Test project is not approved")

    test_directory = REPO_ROOT / test_project

    if not test_directory.is_dir():
        raise ValueError("Test project does not exist")

    if test_directory.resolve() != test_directory:
        raise ValueError("Invalid test directory")

    test_path = test_directory / test_file_name

    with test_path.open("w", encoding="utf-8") as output:
        output.write(content)

    console.print(f"test file {test_path} created")

    return test_path
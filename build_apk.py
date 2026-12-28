import re

def rewrite_inputs(workspace_dir: Path) -> None:
    print("\n=== [2.5. Rewiring Desktop Input -> MobileInput] ===")
    scripts_dir = workspace_dir / "Assets" / "Scripts"
    if not scripts_dir.exists():
        print("Assets/Scripts not found, scanning all Assets/*.cs...")
        scripts_dir = workspace_dir / "Assets"

    pattern = re.compile(r"\bInput\.(GetKey|GetKeyDown|GetKeyUp|GetAxis|GetAxisRaw)\b")
    modified_files = 0

    for cs_file in scripts_dir.rglob("*.cs"):
        if cs_file.name == "MobileInput.cs":
            continue
        text = cs_file.read_text(encoding="utf-8", errors="ignore")
        new_text, count = pattern.subn(r"MobileInput.\1", text)
        if count > 0:
            cs_file.write_text(new_text, encoding="utf-8")
            modified_files += 1

    print(f"Updated input calls across {modified_files} C# scripts.")

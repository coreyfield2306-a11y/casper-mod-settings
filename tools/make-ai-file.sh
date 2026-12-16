#!/bin/sh
# Writes dist/GIVE-THIS-TO-YOUR-AI.md: instructions, setup guide, example mod and the whole kit in one text file.
cd "$(dirname "$0")/.." || exit 1
mkdir -p dist; out=dist/GIVE-THIS-TO-YOUR-AI.md
part() { printf '\n### File: `%s`\n\n```%s\n' "$1" "$2"; sed '1s/^\xEF\xBB\xBF//; s/\r$//' "$1"; printf '\n```\n'; }
{
  sed 's/\r$//' ai/INSTRUCTIONS.md
  printf '\n---\n\n'; sed 's/\r$//; s/^# Setup guide$/# Part 1: Setup guide/' SETUP.md
  printf '\n---\n\n# Part 2: A complete example mod\n\n`HarmonyPath` and `GameManagedDir` are the paths on the builder'"'"'s own computer.\n'
  part examples/ExampleMod/ExampleMod.cs csharp; part examples/ExampleMod/ExampleMod.csproj xml
  printf '\n---\n\n# Part 3: Kit source code\n\nWrite every file exactly as it is here.\n'
  part kit/LICENSE.txt text; part kit/Kit.props xml; for f in kit/Core/*.cs kit/Game/*.cs; do part "$f" csharp; done
} > "$out"
echo "$out: $(wc -c < "$out") bytes, $(grep -c '^### File:' "$out") files"

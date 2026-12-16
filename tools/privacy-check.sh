#!/bin/sh
# Fails if tracked or staged content, file names or commit history hold private data.
# Personal terms come from a list kept OUTSIDE the repository: PRIVACY_TERMS=<file>.
terms="${PRIVACY_TERMS:-$(git config privacy.terms)}"
fail=0
# user folders, e-mail addresses, IPv4 addresses, phone numbers
generic='([A-Za-z]:\\Users\\|/c/Users/|/home/[a-z]|[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}|([0-9]{1,3}\.){3}[0-9]{1,3}|\(?[0-9]{3}\)?[-. ][0-9]{3}[-. ][0-9]{4})'
allow='casper@users\.noreply\.invalid|noreply@anthropic\.com|1\.0\.0\.0|127\.0\.0\.1'
scan() { sed -E "s/($allow)//g" | grep -nE "$generic" && fail=1
         if [ -n "$terms" ] && [ -f "$terms" ]; then printf '%s\n' "$buf" | grep -niF -f "$terms" && fail=1; fi; }
if [ -z "$terms" ] || [ ! -f "$terms" ]; then echo "privacy-check: no term list"; exit 2; fi
for f in $(git ls-files); do [ "$f" = tools/privacy-check.sh ] && continue
  buf="$f
$(git show ":$f")"; printf '%s\n' "$buf" | { scan; [ $fail = 0 ]; } || { echo "  in $f"; fail=1; }; done
buf="$(git log --all --format='%an %ae %cn %ce %B' 2>/dev/null)"
printf '%s\n' "$buf" | { scan; [ $fail = 0 ]; } || { echo "  in commit history"; fail=1; }
[ $fail = 0 ] && echo "privacy-check: PASS" || echo "privacy-check: FAIL"
exit $fail

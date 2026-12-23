time bash scripts/playtest.sh --here 40 > /tmp/p.txt; sed -n '/relay-/,/^To see/p' /tmp/p.txt
cat docs/design/PLAYTEST.md | sed -n '/<!-- playtest: from/,/<!-- playtest: to/p' | grep -v '^<!--' | sed '/^$/d' > /tmp/old; sed '/^SHEET/,$d' /tmp/p.txt | sed '/^$/d' > /tmp/new; diff /tmp/old /tmp/new | head -20; echo DIFFDONE

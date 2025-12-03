# [Day 12 - Hot Springs](https://adventofcode.com/2023/day/12)
The last puzzle of this AOC edition I finished. This was an interesting one to see pop up, having played thousands of [nonograms](https://en.wikipedia.org/wiki/Nonogram) and even made a (horribly inefficient) nonogram solver previously. The brute-force algorithm of the first version of the script works similarly to that, and unsurprisingly didn't stand a chance on Part 2.

Script versions:
* v0: Shift blocks around to find all possible arrangements over the entire row.
* final: Subdivide each row into groups of consecutive possibly damaged springs (`?` and `#`), and partition the blocks among these groups. Within each group, use [stars and bars](https://en.wikipedia.org/wiki/Stars_and_bars_(combinatorics)) and partitions of the blocks among/between known damaged springs (`#`) to count possible arrangements.

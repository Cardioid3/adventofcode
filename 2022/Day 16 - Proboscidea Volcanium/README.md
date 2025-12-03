# [Day 16: Proboscidea Volcanium](https://adventofcode.com/2022/day/16)

Script versions:
* v0: Use an inverse version of [A*](https://en.wikipedia.org/wiki/A*_search_algorithm) (with an upper-bound heuristic) to find the path that releases the most pressure.
* final: Bypass useless valves by replacing chains of zero-flow valves (which I only noticed there were a lot of after [visualising the graph](Tunnel%20Graph%20VisJS.html)) with longer edges. Also check for redundant paths in the open set, and adapt for the two-player case for Part 2.
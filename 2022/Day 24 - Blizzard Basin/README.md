# [Day 24: Blizzard Basin](https://adventofcode.com/2022/day/24)

Script versions:
* v0: Keep a map of the blizzard positions at each point in time, and use [A*](https://en.wikipedia.org/wiki/A*_search_algorithm) to find the optimal path.
* final: Group blizzards by their direction of travel and by line (rows that go up and down and columns that go left and right), to simplify the position updates.
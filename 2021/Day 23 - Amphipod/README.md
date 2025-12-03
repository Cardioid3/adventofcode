# [Day 23: Amphipod](https://adventofcode.com/2021/day/23)
The last-finished puzzle of the year. I used the [A\* algorithm](https://en.wikipedia.org/wiki/A*_search_algorithm) (as I did with probably too many optimisation problems), and it proved a challenge to get it efficient enough to find the answer. The wildly different weights for each amphipod type lead to the algorithm needing to check a lot more possible paths than it otherwise would.

Script versions:
* v1: each pod moves a cell at a time, and A\* is used to find the optimal sequence of moves.
* final: consider all possible multi-cell moves at once (since pods are only allowed to stop moving once on their path), and add a closed list to avoid revisiting game states.

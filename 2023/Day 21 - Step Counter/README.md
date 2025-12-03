# [Day 21 - Step Counter](https://adventofcode.com/2023/day/21)
One of two puzzles this year that I left until the next year to finish Part 2 of.

Script versions:
* v0: My original code for Part 1. It represents the garden layout as a bitmap, and uses bit shifts and row-wise logic to iteratively find the possible positions after `n` steps.
* final: Calculates the shortest distances to all spaces in the garden from a given point, and moves from the starting garden in 8 directions to count reachable spaces on the infinite grid of gardens.<br/>It takes advantage of some observations in the input data to guarantee that the shortest distance to any space on any garden is simply the Manhattan distance to the nearest edge point of the garden, plus the shortest distance from that edge point to the space within the garden. (This is notably not the case for the example input.)<br/>Consequently, gardens that are fully reachable in the given step number can be directly counted as a whole, and only gardens that straddle the limit need to be individually checked.

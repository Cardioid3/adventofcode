# [Day 17: Pyroclastic Flow](https://adventofcode.com/2022/day/17)

\**Korobeiniki* starts playing*

Script versions:
* v0: Represent the chamber as a boolean grid, and drop the full number of rocks to determine the stack height.
* final: Represent rows by ints and use bitwise operations to check for rock collisions, and remove old rows from memory after a row has been filled completely. Drop rocks until a repeating pattern is found in their final positions, then directly calculate the stack height increase for the remaining repeats.
# [Day 24 - Arithmetic Logic Unit](https://adventofcode.com/2021/day/24)
Probably the only ever puzzle I ended up solving without code. My attempts at a general solution were way too slow to get anywhere when run, so I made [a spreadsheet](Day24.ods) to visualise and understand the input algorithm. This revealed some patterns I could work into the code to try to optimise it.

The final script was still very slow, especially for Part 1, and I never actually let it finish execution. At that point, it turned out to be a lot easier just messing with numbers in the spreadsheet to find the solution. I can't see a way to make the code much more efficient without depending even more on logic within my specific input data that isn't addressed in the prompt (which is something I try to avoid doing for AOC).

Script versions:
* v0: run the program on every number counting down from 99999999999999 until a valid one is found.
* v1: keep variable states between digit inputs, so only the parts of the program corresponding to changed digits need to be rerun.
* final: work from left to right in the model number, and only consider cases where x is false if it can be (see the spreadsheet for more details).

package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

-- Part 1: sum of the highest number formed by two digits on each line
local joltage1 = 0
-- Part 2: same for twelve digits
local joltage2 = 0

local function maxDigit(str, start, stop)
	local maxDigit = -1
	local maxI = 0
	for i = start, stop do
		local digit = str:byte(i) - 0x30
		if digit > maxDigit then
			maxDigit = digit
			maxI = i
		end
	end
	return maxDigit, maxI
end

local function maxJoltage(str, batteries)
	local jolt = 0
	-- Find the highest digit on the line (excluding
	-- enough digits at the end to fit in the remaining
	-- batteries), and repeat for the digits after it
	local digit
	local i = 0
	while batteries > 0 do
		batteries = batteries - 1
		digit, i = maxDigit(str, i + 1, #str - batteries)
		jolt = 10 * jolt + digit
	end
	return jolt
end

-- The answer for Part 2 is too big for Lua to handle, so
-- print the individual joltages and add them together in
-- an external calculator
print('Joltages for 12 batteries:')
for line in text:gmatch('%d+') do
	joltage1 = joltage1 + maxJoltage(line, 2)
	local mj2 = maxJoltage(line, 12)
	print(mj2)
	joltage2 = joltage2 + mj2
end

print('Total joltage for 2 batteries:', string.format('%d', joltage1))
print('Total joltage for 12 batteries:', string.format('%d', joltage2))


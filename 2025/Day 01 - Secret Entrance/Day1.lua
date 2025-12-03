package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

local position = 50
local modulus = 100
-- Part 1: turn the dial and count the number of times it stops at 0
local password1 = 0
-- Part 2: count the number of times it hits 0
local password2 = 0

for direction, distance in string.gmatch(text, '([LR])(%d+)') do
	-- For Part 2, count wraparounds using quotients, with two caveats:
	-- if we move left starting at 0, the first wrap isn't a new hit, and
	-- if we move left and stop at 0, we have a hit without a wrap
	local num0s = 0

	if direction == 'L' then
		if position == 0 and distance ~= 0 then
			num0s = num0s - 1
		end
		position = position - distance
	else
		position = position + distance
	end

	num0s = num0s + math.abs(math.floor(position / modulus))

	position = position % modulus
	if position == 0 then
		password1 = password1 + 1
		if direction == 'L' then
			num0s = num0s + 1
		end
	end
	password2 = password2 + num0s
end

print('Actual safe password:', password1)
print('0x434C49434B password:', password2)

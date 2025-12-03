package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

-- Part 1: sum numbers in ranges that are two identical sequences of digits concatenated
local idSum1 = 0
-- Part 2: same, but concatenated any number of times
local idSum2 = 0

local function checkRange(rangeStart, rangeEnd, numParts, invalidIds)
	-- Find the smallest number x that is bigger than
	-- rangeStart when concatenated numParts times
	local x
	if #rangeStart % numParts == 0 then
		-- Length divisible by numParts: take first section
		-- and increment if resulting id is still smaller than rangeStart
		-- (string comparison works here since they're the same length)
		x = string.sub(rangeStart, 0, #rangeStart / numParts)
		if string.rep(x, numParts) < rangeStart then
			x = x + 1
		end
	else
		-- Otherwise, take the next power of 10 up
		x = 10 ^ math.floor(#rangeStart / numParts)
	end

	-- Store id and increment x while id is in range
	rangeEnd = tonumber(rangeEnd)
	local id = tonumber(string.rep(x, numParts))
	while id <= rangeEnd do
		if not invalidIds[id] then
			invalidIds[id] = numParts
		end
		x = x + 1
		id = tonumber(string.rep(x, numParts))
	end
end

for rangeStart, rangeEnd in string.gmatch(text, '(%d+)\-(%d+)') do
	local invalidIds = {}
	-- Check ids with any possible number of repeated parts
	for numParts = 2, #rangeEnd + 1 do
		checkRange(rangeStart, rangeEnd, numParts, invalidIds)
	end
	for id, numParts in pairs(invalidIds) do
		if numParts == 2 then
			idSum1 = idSum1 + id
		end
		idSum2 = idSum2 + id
	end
end

print('Sum of invalid IDs with two repeats:', idSum1)
print('Sum of invalid IDs with any repeats:', idSum2)

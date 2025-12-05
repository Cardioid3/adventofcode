package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'
local BigInt = require('helpers.bigint')

-- Read the ingredient ranges and the values to test
local file = io.open('input.txt', 'r')
local ranges = {}
while true do
	local line = file:read()
	if line == nil or line == '' then break end
	table.insert(ranges, line)
end

local values = {}
while true do
	local line = file:read()
	if line == nil or line == '' then break end
	table.insert(values, line)
end
file:close()

-- Find the longest number in the input text
local numDigits = 0
for _, range in ipairs(ranges) do
	for num in range:gmatch('%d+') do
		numDigits = math.max(numDigits, #num)
	end
end
for _, num in ipairs(values) do
	numDigits = math.max(numDigits, #num)
end
print('Max number of digits:', numDigits)

-- Pad all numbers to that length (to be able to compare them as strings)
-- & sort them
local padNumber = function(str)
	if #str >= numDigits then return str end
	return string.rep('0', numDigits - #str) .. str
end

for i, range in ipairs(ranges) do
	ranges[i] = range:gsub('%d+', padNumber)
end
for i, num in ipairs(values) do
	values[i] = padNumber(num)
end
table.sort(ranges)
table.sort(values)

-- Part 1: count input values that fall within any range
local numFresh = 0

local iRange = 1
local rangeStart, rangeEnd = ranges[iRange]:match('(%d+)-(%d+)')
for _, value in ipairs(values) do
	while value > rangeEnd do
		-- After current range; select next range
		iRange = iRange + 1
		if iRange <= #ranges then
			rangeStart, rangeEnd = ranges[iRange]:match('(%d+)-(%d+)')
		else
			-- Out of ranges; set bounds to a value that comes after any number
			rangeStart = '~'
			rangeEnd = '~'
		end
	end

 	--print('ingredient ' .. value .. ': next range ' .. rangeStart .. '-' .. rangeEnd .. (value >= rangeStart and ' FRESH' or ''))
	if value >= rangeStart then
		-- In current range
		numFresh = numFresh + 1
	else
	end
end
print('Number of fresh ingredients:', numFresh)

-- Part 2: total number of possible values in any range
local totalFresh = BigInt.new(0)
local function addRange(rangeStart, rangeEnd, inclusive)
	totalFresh:iadd(rangeEnd)
	totalFresh:isub(rangeStart)
	if inclusive then
		totalFresh:iadd(1)
	end
end

local lastRangeEnd = ''
for _, range in ipairs(ranges) do
	local rangeStart, rangeEnd = range:match('(%d+)-(%d+)')
	if rangeStart <= lastRangeEnd then
		-- Overlaps previous range; add non-overlapping part
		if lastRangeEnd < rangeEnd then
			addRange(lastRangeEnd, rangeEnd, false)
			lastRangeEnd = rangeEnd
		end
	else
		-- Add entire range
		addRange(rangeStart, rangeEnd, true)
		lastRangeEnd = rangeEnd
	end
end
print('Total number of fresh ingredient IDs:', totalFresh)

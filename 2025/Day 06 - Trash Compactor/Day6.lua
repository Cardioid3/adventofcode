package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'
local BigInt = require('helpers.bigint')

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

local operators = {}
for op in text:gmatch('[*+]') do
	table.insert(operators, op)
end

-- Part 1: add or multiply columns of numbers and sum the results
local values = {}
-- Part 2: add or multiply numbers written vertically and sum
local vertValues = {}

local function addVertValue(i, startPos, num)
	-- Add the current row of digits to the operands for problem i
	local obj = vertValues[i]
	if not obj then
		obj = {startPos=startPos}
		vertValues[i] = obj
	end
	while startPos < obj.startPos do
		-- Add missing columns to the left
		table.insert(obj, 1, '')
		obj.startPos = obj.startPos - 1
	end
	for x = 1, #num do
		-- Append digits to the numbers in each column
		local objPos = x + startPos - obj.startPos
		obj[objPos] = (obj[objPos] or '') .. num:sub(x, x)
	end
end

-- Iterate over numbers in each line of input text
for line in text:gmatch('[%d ]+') do
	local i = 1
	for pos, num in line:gmatch('()(%d+)') do
		addVertValue(i, pos, num)
		-- Do operation for Part 1
		if operators[i] == '*' then
			values[i] = (values[i] or 1) * num
		else
			values[i] = (values[i] or 0) + num
		end
		i = i + 1
	end
end

print('Total answer for horizontal numbers:', BigInt.sum(values))

-- Evaluate operations for Part 2
local vertTotal = BigInt.new(0)
for i, vv in ipairs(vertValues) do
	local answer
	if operators[i] == '*' then
		answer = 1
		for _, num in ipairs(vv) do
			answer = answer * num
		end
	else
		answer = 0
		for _, num in ipairs(vv) do
			answer = answer + num
		end
	end
	vertTotal:iadd(answer)
end
print('Total answer for vertical numbers:', vertTotal)

package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local RangeList = require('RangeList')

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

-- Parse red tiles & store the path as a nested RangeList
local tiles = {}
local grid = RangeList.new()
local function mergeMax(a, b)
	return a:merge(b, math.max)
end
-- Start with the segment between the last and first tiles
local lastX, lastY = text:match('(%d+),(%d+)\n*$')
lastX, lastY = tonumber(lastX), tonumber(lastY)
for x, y in text:gmatch('(%d+),(%d+)') do
	x, y = tonumber(x), tonumber(y)
	table.insert(tiles, {x=x, y=y})
	-- Represent wall directions by numeric values and take the
	-- max to prioritise vertical ones, to help flood fill later
	if y == lastY then
		-- Horizontal
		grid:set(RangeList.new(1, lastX, x), y, y, mergeMax)
	elseif y > lastY then
		-- Vertical, down
		-- Include the bottom cell but not the top cell to simplify
		-- wall pairing when filling (see 2023 Day 18)
		grid:set(RangeList.new(2, lastX, x), lastY + 1, y, mergeMax)
	else
		-- Vertical, up
		grid:set(RangeList.new(3, lastX, x), y + 1, lastY, mergeMax)
	end
	lastX = x
	lastY = y
end

-- Flood fill the path by finding ranges between matching
-- up and down walls (2s and 3s) and replacing them with 1s
for i, row in grid:iterate() do
	local openType = nil
	local closeType = nil
	local openEnd = nil
	local numOpened = 0
	for j = #row.starts - 1, 1, -1 do
		local val = row.values[j]
		if openEnd and val == openType then
			numOpened = numOpened + 1
		elseif openEnd and val == closeType then
			numOpened = numOpened - 1
			if numOpened == 0 then
				row:set(1, row.starts[j], openEnd)
				openEnd = nil
			end
		elseif not openEnd and (val == 2 or val == 3) then
			openEnd = row.starts[j + 1] - 1
			openType = val
			closeType = 5 - val
			numOpened = 1
		end
	end
end

-- Part 1: largest rectangle between any two red tiles in list
local maxArea1 = 0
-- Part 2: largest rectangle between red tiles that stays inside the red/green polygon
local maxArea2 = 0
local function rectCovered(x1, x2, y1, y2)
	return grid:covers(y1, y2, function(row)
		return row:covers(x1, x2)
	end)
end

for i, tile in ipairs(tiles) do
	for j = 1, i - 1 do
		local prevTile = tiles[j]
		local area = (math.abs(tile.x - prevTile.x) + 1) * (math.abs(tile.y - prevTile.y) + 1)
		maxArea1 = math.max(maxArea1, area)
		if area > maxArea2 and rectCovered(tile.x, prevTile.x, tile.y, prevTile.y) then
			maxArea2 = area
		end
	end
end

print('Maximum area between red tiles:', maxArea1)
print('Maximum red/green area between red tiles:', maxArea2)

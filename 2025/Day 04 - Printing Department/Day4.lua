package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

-- Part 1: number of paper rolls with at most 3 neighbours
-- Part 2: total number of rolls affected by repeatedly removing such rolls
local maxNeighbours = 3
local numRemoved = 0

-- Make a grid with each roll's number of neighbours
local nbGrid = {}
local nbPrevRow = {}
for line in string.gmatch(text, '[@.]+') do
	local nbRow = {}
	for x = 1, #line do
		if line:sub(x, x) == '@' then
			local numNeighbours = 0

			-- Check the four previously visited adjacent spots for potential neighbour pairs
			if nbRow[x - 1] ~= nil then
				nbRow[x - 1] = nbRow[x - 1] + 1
				numNeighbours = numNeighbours + 1
			end
			if nbPrevRow[x - 1] ~= nil then
				nbPrevRow[x - 1] = nbPrevRow[x - 1] + 1
				numNeighbours = numNeighbours + 1
			end
			if nbPrevRow[x] ~= nil then
				nbPrevRow[x] = nbPrevRow[x] + 1
				numNeighbours = numNeighbours + 1
			end
			if nbPrevRow[x + 1] ~= nil then
				nbPrevRow[x + 1] = nbPrevRow[x + 1] + 1
				numNeighbours = numNeighbours + 1
			end

			nbRow[x] = numNeighbours
		end
	end

	table.insert(nbGrid, nbRow)
	nbPrevRow = nbRow
end

-- Iteratively find rolls with few enough neighbours, then remove them
local i = 1
repeat
	local toRemove = {}
	for y, row in ipairs(nbGrid) do
		for x, nbCount in pairs(row) do
			if nbCount <= maxNeighbours then
				table.insert(toRemove, {y, x})
			end
		end
	end

	-- i=1 case is answer for Part 1
	print('Iteration ' .. i .. ': ' .. #toRemove .. ' rolls can be removed')

	for _, entry in ipairs(toRemove) do
		-- unpack is either a global or a table field in different Lua versions
		local y, x = (table.unpack or unpack)(entry)
		-- Remove roll & decrement neighbour count for surrounding rolls
		nbGrid[y][x] = nil
		for dy = -1, 1 do
			local row = nbGrid[y + dy]
			if row then
				for dx = -1, 1 do
					if row[x + dx] ~= nil then
						row[x + dx] = row[x + dx] - 1
					end
				end
			end
		end
	end
	numRemoved = numRemoved + #toRemove
	i = i + 1
until #toRemove == 0

print('Total number of rolls removed:', numRemoved)

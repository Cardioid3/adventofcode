package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local function clone(t)
	local new = {}
	for k, v in pairs(t) do
		new[k] = v
	end
	return new
end

local file = io.open('input.txt', 'r')
-- Find start position
local line = file:read()
local start = line:find('S')
if not start then error('No start found') end

-- Part 1: total number of beam splits
local splits = 0

-- Start with a single beam & keep track of the number of
-- timelines (distinct paths) that lead to each x position
local beams = {[start]=1}
line = file:read()
while line do
	-- Continue the last line's beams & find splitters that align with them
	local newBeams = clone(beams)
	for splitterX in line:gmatch('()^') do
		local incoming = beams[splitterX]
		if incoming then
			-- Split beam into the adjacent positions
			splits = splits + 1
			newBeams[splitterX] = nil
			newBeams[splitterX - 1] = (newBeams[splitterX - 1] or 0) + incoming
			newBeams[splitterX + 1] = (newBeams[splitterX + 1] or 0) + incoming
		end
	end
	beams = newBeams
	line = file:read()
end
file:close()

print('Total splits:', splits)

-- Part 2: total number of timelines
-- Sum the number of paths to each end position
local paths = 0
for _, v in pairs(beams) do
	paths = paths + v
end
print('Total timelines:', paths)

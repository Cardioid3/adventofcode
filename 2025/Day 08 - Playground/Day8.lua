package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local function dist(a, b)
	return math.sqrt((a[1] - b[1])^2 + (a[2] - b[2])^2 + (a[3] - b[3])^2)
end
local function boxToString(b)
	return table.concat(b, ',')
end

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

local isExample = text:find('^162,817,812')

-- Parse boxes
local boxes = {}
for x, y, z in text:gmatch('(%d+),(%d+),(%d+)') do
	table.insert(boxes, {
		tonumber(x), tonumber(y), tonumber(z),
		group=0
	})
end
print('Boxes:', #boxes)

-- List all pairs of boxes & sort by distance
local boxPairs = {}
for i, box in ipairs(boxes) do
	for j = 1, i - 1 do
		table.insert(boxPairs, {j, i, distance=dist(boxes[j], box)})
	end
end
print('Box pairs:', #boxPairs)
print()

table.sort(boxPairs, function(a,b) return a.distance < b.distance end)

-- Iteratively connect the closest pairs of boxes
local groups = {}
local numPairs1 = isExample and 10 or 1000

for i, pair in ipairs(boxPairs) do
	local box1 = boxes[pair[1]]
	local box2 = boxes[pair[2]]
	local connGroup
	if box1.group == 0 then
		if box2.group == 0 then
			-- New group
			connGroup = {box1, box2}
			table.insert(groups, connGroup)
			box1.group = #groups
			box2.group = #groups
		else
			-- Add box1 to box2's group
			connGroup = groups[box2.group]
			box1.group = box2.group
			table.insert(connGroup, box1)
		end
	elseif box2.group == 0 then
			-- Add box2 to box1's group
			connGroup = groups[box1.group]
			box2.group = box1.group
			table.insert(connGroup, box2)
	elseif box1.group ~= box2.group then
		-- Merge groups into box1's group
		local fromG = box2.group
		local toG = box1.group
		connGroup = groups[toG]
		for _, box in ipairs(groups[fromG]) do
			table.insert(connGroup, box)
			box.group = toG
		end
		groups[fromG] = {}
	end

	-- Part 1: multiply the largest three group sizes after 1k pairs
	if i == numPairs1 then
		local top3 = {0, 0, 0}
		for _, g in ipairs(groups) do
			if #g > top3[1] then
				top3[1] = #g
				table.sort(top3)
			end
		end
		print('Largest three circuit sizes after ' .. numPairs1
			.. ' pairs: ' .. table.concat(top3, ', '))
		print('Product: ', top3[1] * top3[2] * top3[3])
	end

	-- Part 2: multiply xs for the pair that links all boxes
	if connGroup and #connGroup == #boxes then
		print('Final pair connected: ' .. boxToString(box1) .. ' and ' .. boxToString(box2))
		print('Product of X coords:', box1[1] * box2[1])
		break
	end
end

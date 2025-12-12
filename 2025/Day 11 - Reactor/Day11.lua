package.path = 'C:/Source/Git/adventofcode/2025/?.lua;' .. package.path
require 'aoc_helpers'

local function tableToString(t)
  local str = ''
  for k, v in pairs(t) do
    if #str ~= 0 then str = str .. ', ' end
    str = str .. k .. ':' .. tostring(v) end
  return str
end

local file = io.open('input.txt', 'r')
local text = file:read('*all')
file:close()

local outputs = {}
for devName, devOut in text:gmatch('(%w+): ([%w ]+)') do
	local outDevs = {}
	for dev in devOut:gmatch('%w+') do
		table.insert(outDevs, dev)
	end
	outputs[devName] = outDevs
end

local function countPaths(fromDev, toDev, throughDevs)
	local throughMap = {}
	local targetMap = 0
	if throughDevs then
		-- Assign each required intermediary device to a power of 2
		-- to represent whether paths have visited them by a numeric bit-map
		local i = 1
		for _, dev in ipairs(throughDevs) do
			throughMap[dev] = i
			targetMap = targetMap + i
			i = 2 * i
		end
	end

	-- Keep an open set of devices, with the number of paths to them for each bitmap value
	local pathStack = {[fromDev] = {[0]=1} }
	local outPaths = {}
	while true do
		local dev, pathCounts = next(pathStack)
		if not dev then break end
		--print(dev, tableToString(pathCounts))
		pathStack[dev] = nil
		-- Continue paths to each output device
		for _, nextDev in ipairs(outputs[dev] or {}) do
			local newCounts
			-- If it's the destination device, update output table directly;
			-- else add/update stack entry
			if nextDev == toDev then
				newCounts = outPaths
			else
				newCounts = pathStack[nextDev]
				if not newCounts then
					newCounts = {}
					pathStack[nextDev] = newCounts
				end
			end

			for k, count in pairs(pathCounts) do
				if throughMap[nextDev] then
					-- Add bit to bitmap (assume there's no loops so the bit won't be set yet)
					k = k + throughMap[nextDev]
				end
				newCounts[k] = (newCounts[k] or 0) + count
			end
  		--print('- Move to: ' .. nextDev, tableToString(newCounts))
		end
	end
	-- Return number of paths to the target that have visited all intermediaries
	return outPaths[targetMap] or 0
end

print('Paths from you to out:', countPaths('you', 'out'))
print('Paths from svr to out through dac and fft:', countPaths('svr', 'out', {'dac', 'fft'}))

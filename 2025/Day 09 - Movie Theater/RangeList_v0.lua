-- Original version of the helper class, representing
-- a set of ranges as a flat list of start and end positions
local RangeList = {}
RangeList.__index = RangeList
function RangeList.new(...)
	local rl = setmetatable({}, RangeList)
	for i=1, #arg, 2 do
		if not arg[i] or not arg[i + 1] then error('nil') end
		table.insert(rl, math.min(arg[i], arg[i + 1]))
		table.insert(rl, math.max(arg[i], arg[i + 1]))
	end
	return rl
end

function RangeList:__tostring()
	local str = ''
	local i = 1
	while self[i] do
		if i ~= 1 then str = str .. ', ' end
		str = str .. self[i] .. '-' .. self[i + 1]
		i = i + 2
	end
	return str
end

function RangeList:length()
	local length = 0
	local i = 1
	while self[i] do
		length = length + (self[i + 1] - self[i] + 1)
	end
	return length
end

function RangeList:overlaps(other)
	local i = 1
	local j = 1
	while self[i] and other[j] do
		-- Check if these two ranges overlap
		if self[i] <= other[j + 1] and other[j] <= self[i + 1] then
			return true
		end
		-- Move the lower range to the next one
		if self[i] < other[j] then
			i = i + 2
		else
			j = j + 2
		end
	end
	return false
end

function RangeList:contains(other)
	if #self > 2 or #other > 2 then
		error('multi-ranges not implemented')
	end
	return self[1] <= other[1] and self[2] >= other[2]
end

function RangeList:remove(other)
	local i = 1
	local j = 1
	while self[i] and other[j] do
		if self[i] < other[j] then
			if self[i + 1] < other[j] then
				i = i + 2
			elseif self[i + 1] <= other[j + 1] then
				self[i + 1] = other[j] - 1
				i = i + 2
			else
				table.insert(self, i + 2, other[j + 1] + 1)
				table.insert(self, i + 3, self[i + 1])
				self[i + 1] = other[j] - 1
				i = i + 2
				j = j + 2
			end
		else
			if self[i + 1] <= other[j + 1] then
				table.remove(self, i + 1)
				table.remove(self, i)
			elseif self[i] <= other[j + 1] then
				self[i] = other[j + 1] + 1
				j = j + 2
			else
				j = j + 2
			end
		end
	end
end

return RangeList

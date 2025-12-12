local function overlaps(aStart, aEnd, bStart, bEnd)
	return aStart <= bEnd and bStart <= aEnd
end

-- Helper class for sets of ranges with arbitrary values,
-- stored as a list of values and range starts (with each
-- range i ending at starts[i + 1] - 1)
local RangeList = {}
RangeList.__index = RangeList
function RangeList.new(value, rStart, rEnd)
	local rl = setmetatable({
		values = {},
		starts = {}
	}, RangeList)
	if rStart and rEnd then
		rl:set(value, rStart, rEnd)
	end
	return rl
end
RangeList.BLANK = '__blank'

function RangeList:__tostring()
	local str = ''
	for i = 1, #self.starts - 1 do
		local val = self.values[i]
		str = str .. self.starts[i] .. ' ['
			.. (val == RangeList.BLANK and 'BLANK' or tostring(val))
			.. '] '
	end
	str = str .. (self.starts[#self.starts] or '[BLANK]')
	return str
end

function RangeList:__eq(other)
	if #self.starts ~= #other.starts then
		return false
	end
	for i=1, #self.starts do
		if self.starts[i] ~= other.starts[i]
		or self.values[i] ~= other.values[i] then
			return false
		end
	end
	return true
end

function RangeList:clone()
	local rl = RangeList.new()
	for i=1, #self.starts do
		rl.values[i] = self.values[i]
		rl.starts[i] = self.starts[i]
	end
	return rl
end

function RangeList:hasValue(i)
	return self.values[i] and self.values[i] ~= RangeList.BLANK
end

function RangeList:iterate()
	-- generates (i, value, start, end) for non-blank ranges
	return function(rl, i)
		repeat
			i = i + 1
			if not rl.starts[i + 1] then
				return nil
			end
		until rl:hasValue(i)
		return i, rl.values[i], rl.starts[i], rl.starts[i + 1] - 1
	end, self, 0
end

function RangeList:merge(other, mergeFunction)
	local out = self:clone()
	for i, val, rStart, rEnd in other:iterate() do
		out:set(val, rStart, rEnd, mergeFunction)
	end
	return out
end

function RangeList:set(value, rStart, rEnd, mergeFunction)
	if value == nil then value = RangeList.BLANK end
	if rStart > rEnd then
		rStart, rEnd = rEnd, rStart
	end
	if #self.starts == 0 then
		-- Initialize
		self.starts = {rStart, rEnd + 1}
		self.values = {value}
		return
	end

	local i = #self.starts
	if self.starts[i] <= rStart then
		-- Add to end (directly or with a blank range between)
		if self.starts[i] < rStart then
			self.values[i] = RangeList.BLANK
			i = i + 1
		end
		self.starts[i] = rStart
		self.starts[i + 1] = rEnd + 1
		self.values[i] = value
		return
	end

	-- Find the interval containing rStart (including before starts[1])
	i = 0
	while self.starts[i + 1] <= rStart do
		i = i + 1
	end

	local newValue = value
	if self:hasValue(i) and mergeFunction then
		newValue = mergeFunction(self.values[i], value)
		assert(newValue ~= nil)
	end

	if (not self.starts[i] or self.starts[i] < rStart)
	and newValue ~= (self.values[i] or RangeList.BLANK) then
		-- Add space at beginning or split range i at rStart
		table.insert(self.starts, i + 1, rStart)
		table.insert(self.values, i + 1,
			i > 0 and self.values[i] or RangeList.BLANK)
		i = i + 1
	end

	-- Modify values until rEnd
	repeat
		newValue = value
		if self:hasValue(i) and mergeFunction then
			newValue = mergeFunction(self.values[i], value)
			assert(newValue ~= nil)
		end

		if (not self.starts[i + 1] or self.starts[i + 1] > rEnd + 1)
		and newValue ~= (self.values[i] or RangeList.BLANK) then
			-- Add space at end or split range i at rEnd
			table.insert(self.values, i + 1,
				i < #self.starts and self.values[i] or RangeList.BLANK)
			table.insert(self.starts, i + 1, rEnd + 1)
		end
		-- Fill or merge current range with input value
		self.values[i] = newValue
		-- Combine duplicate ranges
		if i > 0 and self.values[i] == self.values[i - 1] then
			table.remove(self.starts, i)
			table.remove(self.values, i)
		else
			i = i + 1
		end
	until not self.starts[i] or self.starts[i] >= rEnd + 1

	return self
end

function RangeList:covers(rStart, rEnd, valueFunction)
	-- returns false if there is any blanks, or any values
	-- not satisfying valueFunction, within the given range
	if rStart > rEnd then
		rStart, rEnd = rEnd, rStart
	end
	if rStart < self.starts[1] or rEnd >= self.starts[#self.starts] then
		return false
		end
	local i = 1
	while self.starts[i] <= rEnd do
		if overlaps(self.starts[i], self.starts[i + 1] - 1, rStart, rEnd) then
			if not self:hasValue(i)
			or valueFunction and not valueFunction(self.values[i]) then
				return false
			end
		end
		i = i +1
	end
	return true
end

--~ local function sum(a,b) return a + b end
--~ local rl = RangeList.new()
--~ print(rl)
--~ rl:set(1, 7, 10)
--~ print(rl)
--~ rl:set(2, 4, 7)
--~ print(rl)
--~ rl:set(3, 0, 2)
--~ print(rl)

return RangeList

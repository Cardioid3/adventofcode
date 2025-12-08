-- Helper functions for generating chunks from values of different types
local function nextStringChunk(state, i)
	-- return substrings of length chunkSize starting from the end
	local subEnd = #state.str - i * state.chunkSize
	if (subEnd <= 0) then
		return nil
	end
	local subStart = math.max(1, subEnd - state.chunkSize + 1)
	i = i + 1
	local chunk = state.str:sub(subStart, subEnd)
	return i, tonumber(chunk)
end

local function nextNumberChunk(state, i)
	-- return and remove the N least significant digits
	if state.num == 0 then
		return nil
	end
	i = i + 1
	local chunk = state.num % state.maxValue
	state.num = math.floor(state.num / state.maxValue)
	if state.num == -1 and chunk > 0 then
		-- Final chunk of negative number; keep negative
		chunk = chunk - state.maxValue
		state.num = 0
	end
	return i, chunk
end

local function chunks(item, chunkSize)
	-- iterator function
	local iType = type(item)
	if iType == 'string' then
		if item.sub(1, 1) == '-' then
			error('negative string literal not implemented', 2)
		end
		return nextStringChunk, {str=item, chunkSize=chunkSize}, 0
	elseif iType == 'number' then
		return nextNumberChunk, {num=item, maxValue=10 ^ chunkSize}, 0
	elseif iType == 'table' then
		-- BigInt
		if chunkSize and item._chunkSize ~= chunkSize then
			error('chunk size mismatch')
		end
		return ipairs(item)
	end
end

-- Represent large integers as a list of chunks of chunkSize digits;
-- negative numbers are in ten's complements
-- with a negative most significant chunk
local BigInt = {}
BigInt.__index = BigInt
function BigInt.new(n, chunkSize)
	chunkSize = chunkSize or (type(n) == 'table' and n._chunkSize) or 12
	local maxValue = 10 ^ chunkSize
	local bi = setmetatable({
		_chunkSize = chunkSize,
		_maxValue = maxValue
	}, BigInt)
	for i, chunk in chunks(n, chunkSize) do
		bi[i] = chunk
	end
	return bi
end

function BigInt:__tostring()
	local str = ''
	local negative = #self > 0 and self[#self] < 0
	local carry = 0
	for i = 1, #self do
		local chunk = self[i]
		if negative then
			-- Calculate complement to get absolute value
			chunk = chunk + carry
			carry = 0
			if chunk < 0 then
				chunk = math.abs(chunk)
			elseif chunk ~= 0 then
				chunk = self._maxValue - chunk
				carry = 1
			end
		end
		-- Pad chunk with 0s & concatenate
		chunk = tostring(chunk)
		str = string.rep('0', self._chunkSize - #chunk) .. chunk .. str
	end
	-- Remove leading 0s and add sign
	str = #str ~= 0 and str:gsub('^0+(%d)', '%1') or '0'
	if negative then str = '-' .. str end
	return str
end

function BigInt:_toStringWithChunks()
	-- for debugging: convert number & list chunks
	local str = tostring(self) .. ' [' .. tostring(self[#self] or '')
	for i = #self - 1, 1, -1 do
		str = str .. ',' .. tostring(self[i])
	end
	return str .. ']'
end

function BigInt:__add(n)
	return BigInt.new(n, self._chunkSize):iadd(self)
end

function BigInt:__sub(n)
	return BigInt.new(self, self._chunkSize):isub(n)
end

function BigInt:iadd(n, sub)
	-- Add in place
	local carry = 0
	local i = 1
	local factor = sub and -1 or 1
	for iChunk, newChunk in chunks(n, self._chunkSize) do
		i = iChunk
		local sum = factor * newChunk + (self[i] or 0) + carry
		self[i] = sum % self._maxValue
		carry = math.floor(sum / self._maxValue)
	end
	while carry ~= 0 do
		if carry == -1 and not self[i + 1] then
			-- Final chunk of negative number; keep negative
			self[i] = self[i] - self._maxValue
			break
		end
		i = i + 1
		local sum = (self[i] or 0) + carry
		self[i] = sum % self._maxValue
		carry = math.floor(sum / self._maxValue)
	end
	return self
end

function BigInt:isub(n)
	-- Subtract in place
	return self:iadd(n, true)
end

function BigInt.sum(n, ...)
	local sum
	if #arg == 0 and type(n) == 'table' and not n._chunkSize then
		-- one non-BigInt table arg: sum values in table
		sum = BigInt.new(0)
		for _, v in ipairs(n) do
			sum:iadd(v)
		end
	else
		-- otherwise, sum all arguments
		sum = BigInt.new(n)
		for _, v in ipairs(arg) do
			sum:iadd(v)
		end
	end
	return sum
end

-- Tests
--~ print(BigInt.new(0, 1):_toStringWithChunks())
--~ print(BigInt.new(-1, 1):_toStringWithChunks())
--~ print(BigInt.new(-9, 1):_toStringWithChunks())
--~ print(BigInt.new(-10, 1):_toStringWithChunks())
--~ print(BigInt.new(-11, 1):_toStringWithChunks())
--~ print(BigInt.new(-19, 1):_toStringWithChunks())
--~ print(BigInt.new(-20, 1):_toStringWithChunks())
--~ print(BigInt.new(-21, 1):_toStringWithChunks())
--~ print(BigInt.new(-89, 1):_toStringWithChunks())
--~ print(BigInt.new(-90, 1):_toStringWithChunks())
--~ print(BigInt.new(-91, 1):_toStringWithChunks())
--~ print(BigInt.new(-99, 1):_toStringWithChunks())
--~ print(BigInt.new(-100, 1):_toStringWithChunks())
--~ print(BigInt.new(-101, 1):_toStringWithChunks())
--~ function testAdd(a, b, chunkSize)
--~ 	local bi = BigInt.new(a, chunkSize)
--~ 	print(' ' .. bi:_toStringWithChunks())
--~ 	print(' + ' .. tostring(b))
--~ 	local res = bi + b
--~ 	print(' = ' .. res:_toStringWithChunks())
--~ 	bi:iadd(b)
--~ 	print(' = ' .. bi:_toStringWithChunks())
--~ end
--~ testAdd(-2000, 1500, 3)
--~ testAdd(-2000000, 1, 3)

return BigInt

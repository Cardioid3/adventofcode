local bit = require("bit") -- LuaBitOps

-- Original binary version of BigInt;
-- more efficient but a lot harder to print in decimal
local BigInt = {}
function BigInt.new(n, chunkSize)
	local mask = bit.lshift(1, chunkSize) - 1
	local bi = setmetatable({
		_chunkSize = chunkSize,
		_mask = mask
	}, BigInt)
	while n > 0 do
		table.insert(bi, bit.band(n, mask))
		n = bit.rshift(n, chunkSize)
	end
	return bi
end

return BigInt

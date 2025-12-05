local maxDepth = 4

local function printTable(t, name, depth)
	depth = depth or 0
	local indent = string.rep('  ', depth)
	local nextIndent = string.rep('  ', depth + 1)
	print(indent .. (name and name .. ': ' or '') .. '{')
	if depth <= maxDepth then
		for k, v in pairs(t) do
			local vtype = type(v)
			if vtype == 'function' then
				print(nextIndent .. k .. ': function')
			elseif vtype == 'table' then
				printTable(v, k, depth + 1)
			elseif vtype == 'string' then
				print(nextIndent .. k .. ': \'' .. v .. '\'')
			else
				print(nextIndent .. k .. ': ' .. tostring(v))
			end
		end
	else
		print(nextIndent .. '...')
	end
	print(indent .. '}')
end

--~ printTable({1, '2', k1='a', true, k2={1, '2', printTable}})
return printTable

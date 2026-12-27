-- Audi RS6-R ABT: its name and maker in the game (car card, phone, shop). The game's text can only be reworded, not added to, so the car
-- points at two labels of the game that no car or maker of its uses, and this script gives those the right words.
local WORDS = { [vise.joaat("barrage")] = "RS6-R ABT", [vise.joaat("vulcar")] = "Audi" }
local left, wait = {}, 0
for label in WORDS do left[label] = true end
local function text(s)
    local b = buffer.create(#s + 1)
    buffer.writestring(b, 0, s)
    return b
end
vise.on_tick(function(dt)
    wait -= dt
    if wait > 0 or next(left) == nil then return end
    wait = 1 -- the game's text may not be loaded yet: once a second until it is
    for label in table.clone(left) do
        local ok, set = pcall(vise.native.call, "VISE::_SET_TEXT_LABEL", "u32,buf->b", label, text(WORDS[label]))
        if ok and set then
            left[label] = nil
            vise.log("AudiNames: " .. string.format("%08X", label) .. " reads " .. WORDS[label])
        end
    end
end)
vise.on_unload(function(reason)
    if reason == "shutdown" then return end
    for label in WORDS do pcall(vise.native.call, "VISE::_CLEAR_TEXT_LABEL", "u32->b", label) end
end)

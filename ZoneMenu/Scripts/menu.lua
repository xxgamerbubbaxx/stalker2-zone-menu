-- Menu state and navigation. No game calls in here.
local Menu = {}
Menu.__index = Menu

function Menu.new(root, visible_rows, run)
    return setmetatable({
        stack = { { title = "ZONE MENU", page = root, cursor = 1 } },
        rows = visible_rows,
        run = run,          -- run(command) -> ok, error
        open = false,
        status = "",
        toggles = {},       -- entry -> true while on
        choice = {},        -- entry -> index into entry.values
        armed = nil,        -- entry waiting for a second press
    }, Menu)
end

function Menu:top() return self.stack[#self.stack] end

function Menu:entry()
    local top = self:top()
    return top.page[top.cursor]
end

function Menu:value(entry)
    if not entry.values then return nil end
    return entry.values[self.choice[entry] or entry.start or 1]
end

function Menu:move(step)
    local top = self:top()
    top.cursor = (top.cursor - 1 + step) % #top.page + 1
    self.armed = nil
end

function Menu:adjust(step)
    local entry = self:entry()
    if not entry.values then return end
    local index = self.choice[entry] or entry.start or 1
    self.choice[entry] = (index - 1 + step) % #entry.values + 1
end

-- Closes the menu when already on the first page.
function Menu:back()
    self.armed = nil
    if #self.stack > 1 then
        table.remove(self.stack)
    else
        self.open = false
    end
end

function Menu:send(command)
    local ok, err = self.run(command)
    self.status = ok and ("Sent: " .. command) or ("Failed: " .. tostring(err))
    return ok
end

function Menu:select()
    local entry = self:entry()
    if entry.page then
        self.stack[#self.stack + 1] = { title = entry[1], page = entry.page, cursor = 1 }
        return
    end
    if entry.confirm and self.armed ~= entry then
        self.armed = entry
        self.status = "Press select again to confirm"
        return
    end
    self.armed = nil
    if entry.on then
        local turn_on = not self.toggles[entry]
        if self:send(turn_on and entry.on or entry.off) then
            -- Entries sharing an "off" command control the same thing.
            for _, other in ipairs(self:top().page) do
                if other.off == entry.off then self.toggles[other] = nil end
            end
            self.toggles[entry] = turn_on or nil
        end
    elseif entry.values then
        self:send(entry.cmd:format(tostring(self:value(entry))))
    else
        self:send(entry.cmd)
    end
end

function Menu:reset_toggles() self.toggles = {} end

-- Returns title, rows ({ text, selected }) and status for drawing.
function Menu:view()
    local top = self:top()
    local total = #top.page
    local first = math.max(1, math.min(top.cursor - math.floor(self.rows / 2), total - self.rows + 1))
    local rows = {}
    for i = first, math.min(total, first + self.rows - 1) do
        local entry = top.page[i]
        local text = entry[1]
        if entry.page then
            text = text .. "  >"
        elseif entry.on then
            text = text .. (self.toggles[entry] and "  [ON]" or "  [OFF]")
        elseif entry.values and #entry.values > 1 then
            text = text .. "  < " .. tostring(self:value(entry)) .. " >"
        end
        rows[#rows + 1] = { text = text, selected = i == top.cursor }
    end
    return ("%s  (%d/%d)"):format(top.title, top.cursor, total), rows, self.status
end

return Menu

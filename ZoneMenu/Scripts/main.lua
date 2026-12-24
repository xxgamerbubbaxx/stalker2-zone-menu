-- Zone Menu: in-game mod menu for S.T.A.L.K.E.R. 2, loaded by UE4SS.
local UEHelpers = require("UEHelpers")
local config = require("config")
local Menu = require("menu")
local pages = require("pages")

local COLLAPSED, HIT_TEST_INVISIBLE = 1, 3 -- ESlateVisibility
local WHITE  = { R = 0.85, G = 0.85, B = 0.80, A = 1 }
local YELLOW = { R = 1.00, G = 0.65, B = 0.05, A = 1 }
local GREY   = { R = 0.45, G = 0.45, B = 0.42, A = 1 }

local function log(message) print("[ZoneMenu] " .. tostring(message) .. "\n") end

local function valid(object) return object ~= nil and object:IsValid() end

local function run_command(command)
    local ok, err = pcall(function()
        local controller = UEHelpers.GetPlayerController()
        if not valid(controller) then error("load a save first", 0) end
        UEHelpers.GetKismetSystemLibrary():ExecuteConsoleCommand(
            UEHelpers.GetWorldContextObject(), command, controller)
    end)
    log((ok and "sent: " or "failed: ") .. command .. (ok and "" or " (" .. tostring(err) .. ")"))
    return ok, err
end

local menu = Menu.new(pages, config.visible_rows, run_command)

-- Drawing ------------------------------------------------------------------

local ui -- { widget, lines }
local draw_failed = false

local function construct(class_name, outer)
    local class = StaticFindObject("/Script/UMG." .. class_name)
    if not valid(class) then error("UMG class not found: " .. class_name, 0) end
    local object = StaticConstructObject(class, outer)
    if not valid(object) then error("could not create " .. class_name, 0) end
    return object
end

local function build_ui()
    local widget = construct("UserWidget", UEHelpers.GetGameInstance())
    local tree = construct("WidgetTree", widget)
    widget.WidgetTree = tree

    local panel = construct("Border", tree)
    tree.RootWidget = panel
    panel:SetBrushColor({ R = 0.01, G = 0.012, B = 0.01, A = 0.88 })
    panel:SetPadding({ Left = 18, Top = 14, Right = 18, Bottom = 14 })

    local box = construct("VerticalBox", tree)
    panel:SetContent(box)

    local lines = {}
    for i = 1, config.visible_rows + 3 do -- title, rows, status, key help
        local line = construct("TextBlock", tree)
        line.Font.Size = config.font_size
        box:AddChildToVerticalBox(line)
        lines[i] = line
    end

    widget:AddToViewport(9999)
    widget:SetPositionInViewport({ X = config.x, Y = config.y }, false)
    widget:SetDesiredSizeInViewport({
        X = config.font_size * 36,
        Y = #lines * config.font_size * 1.75 + 28,
    })
    return { widget = widget, lines = lines }
end

local function put(line, text, color)
    line:SetText(FText(text))
    line:SetColorAndOpacity({ SpecifiedColor = color, ColorUseRule = 0 })
end

local function draw()
    local alive = ui and valid(ui.widget) and ui.widget:IsInViewport()
    if not menu.open then
        if alive then ui.widget:SetVisibility(COLLAPSED) end
        return
    end
    if not alive then ui = build_ui() end -- first use, or a level load removed it

    local title, rows, status = menu:view()
    local lines = ui.lines
    put(lines[1], title, YELLOW)
    for i = 1, config.visible_rows do
        local row = rows[i]
        if row then
            put(lines[i + 1], (row.selected and "> " or "   ") .. row.text,
                row.selected and YELLOW or WHITE)
        else
            put(lines[i + 1], " ", WHITE)
        end
    end
    put(lines[config.visible_rows + 2], status ~= "" and status or " ", GREY)
    put(lines[config.visible_rows + 3], "Arrows: move/change   Enter: select   Backspace: back", GREY)
    ui.widget:SetVisibility(HIT_TEST_INVISIBLE)
end

local function refresh()
    local ok, err = pcall(draw)
    if ok then return end
    ui = nil
    if not draw_failed then
        draw_failed = true
        log("could not draw the panel, using this log instead: " .. tostring(err))
    end
    if menu.open then
        local title, rows, status = menu:view()
        log(title)
        for _, row in ipairs(rows) do log((row.selected and "> " or "  ") .. row.text) end
        if status ~= "" then log(status) end
    end
end

-- Input --------------------------------------------------------------------

local function bind(name, action, always)
    local key_name = config.keys[name]
    local key = Key[key_name]
    if not key then
        log("unknown key in config.lua: " .. name .. " = " .. tostring(key_name))
        return
    end
    RegisterKeyBind(key, function()
        -- Key callbacks run off the game thread; UObjects must not be touched there.
        ExecuteInGameThread(function()
            if not (menu.open or always) then return end
            local ok, err = pcall(action)
            if not ok then log(err) end
            refresh()
        end)
    end)
end

bind("toggle", function() menu.open = not menu.open end, true)
bind("up",     function() menu:move(-1) end)
bind("down",   function() menu:move(1) end)
bind("left",   function() menu:adjust(-1) end)
bind("right",  function() menu:adjust(1) end)
bind("select", function() menu:select() end)
bind("back",   function() menu:back() end)

-- Loading a save restarts the player, so stop showing old toggles as on.
local hooked, hook_error = pcall(RegisterHook,
    "/Script/Engine.PlayerController:ClientRestart",
    function() menu:reset_toggles() end)
if not hooked then log("toggle reset unavailable: " .. tostring(hook_error)) end

log("loaded, press " .. tostring(config.keys.toggle) .. " in game")

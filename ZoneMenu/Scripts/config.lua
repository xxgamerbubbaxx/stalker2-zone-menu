-- Zone Menu settings. Edit, save, then restart the game.
-- Key names: https://docs.ue4ss.com/lua-api/table-definitions/key.html
return {
    keys = {
        toggle = "INS",
        up     = "UP_ARROW",
        down   = "DOWN_ARROW",
        left   = "LEFT_ARROW",
        right  = "RIGHT_ARROW",
        select = "RETURN",
        back   = "BACKSPACE",
    },

    -- Panel position (pixels from the top left), text size and rows shown.
    x = 40,
    y = 80,
    font_size = 16,
    visible_rows = 14,

    -- Your own console commands. They show up under "Custom".
    custom = {
        { "Add all notes", "XAddAllNotes" },
        -- { "Label in the menu", "Command to run" },
    },
}

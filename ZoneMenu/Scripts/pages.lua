-- Menu contents. IDs and commands come from community lists for patch 2.0.
--
-- Entry types:
--   { label, page = {...} }                          opens a submenu
--   { label, cmd = "..." }                           runs a command
--   { label, cmd = "... %s", values = {...} }        left/right picks the value
--   { label, on = "...", off = "..." }               toggle
--   confirm = true                                   asks for a second press
local config = require("config")

local GIVE = "XCreateItemInInventoryByID %s 0 %%s 1"

local function give(ids, quantities)
    local page = {}
    for _, id in ipairs(ids) do
        page[#page + 1] = { id, cmd = GIVE:format(id), values = quantities }
    end
    return page
end

local function each(command, names)
    local page = {}
    for _, name in ipairs(names) do
        page[#page + 1] = { name, cmd = command .. " " .. name }
    end
    return page
end

local hours = {}
for h = 0, 23 do hours[#hours + 1] = h end

local weather = {
    "Clearly", "Cloudy", "Fogy", "Stormy", "LightRainy",
    "Rainy", "Thundery", "CalmBeforeEmission",
}

local items = {
    { "Medical", page = give({
        "Medkit", "ArmyMedkit", "ScientificMedkit", "Bandage",
        "Antirad", "PSYBlocker", "Hercules",
    }, { 1, 5, 10, 25 }) },
    { "Food and drink", page = give({
        "Bread", "CannedFood", "Sausage", "Water", "Milk",
    }, { 1, 5, 10, 25 }) },
    { "Ammo", page = give({
        "A918D", "A918A", "A919D", "A919A", "A045D", "A045A",
        "A545D", "A545A", "A545E", "A762D", "A762A",
        "A762NATOD", "A762NATOA", "A762NATOS",
        "A012D", "A012A", "A012S", "AVOG",
    }, { 30, 60, 120, 300, 1 }) },
    { "Grenades", page = give({ "GrenadeRGD5", "GrenadeF1" }, { 1, 5, 10 }) },
    { "Weapons", page = give({
        "GunAK74_ST", "GunM16_ST", "Gun_Combatant_AR", "Gun_Novator_AR",
        "GunPM_HG", "GunAPB_HG", "GunRhino_HG", "GunM10_HG",
        "Gun_ProjectY_HG", "Gun_Deadeye_HG",
        "GunViper_PP", "GunIntegral_PP", "GunZubr_PP", "GunBucket_PP",
        "Gun_Silence_SMG", "GunObrez_SG", "GunSPSA_SG", "Gun_Margach_SG",
        "GunSVU_SP", "GunGauss_SP", "GunRpg7_GL",
    }, { 1 }) },
    { "Armor", page = give({
        "Jacket_Bandit_Armor", "Newbee_Neutral_Armor", "Jemmy_Neutral_Armor",
        "Zorya_Tourist_Armor", "UltraLight_Mercenaries_Armor",
        "SEVA_Neutral_Armor", "SEVA_Monolith_Armor", "SEVA_Spark_Armor",
        "Battle_Dolg_End_Armor", "HeavyAnomaly_SIRCA_Armor",
        "Exoskeleton_Neutral_Armor", "HeavyExoskeleton_Varta_Armor",
    }, { 1 }) },
    { "Artifacts", page = give({
        "EArtifactFlash", "EArtifactSoul", "EArtifactBattery",
        "EArtifactMoonlight", "EArtifactSnowflake", "EArtifactDummy",
        "EArtifactJellyFish", "FArtifactCrystal", "FArtifactMomsBeads",
        "FArtifactFireBall", "GArtifactNightStar", "GArtifactGoldFish",
        "GArtifactCompass", "GArtifactSpring", "GArtifactWrenched",
        "GArtifactBloodStone", "CArtifactCrystalThorn", "CArtifactKolobok",
        "CArtifactBubble", "CArtifactSlug", "AArtifactWeirdBolt",
        "AArtifactWeirdBall", "AArtifactWeirdFlower", "AArtifactWeirdKettle",
    }, { 1 }) },
    { "Detectors", page = give({ "Echo", "Bear", "Veles", "Gilka" }, { 1 }) },
}

local root = {
    { "Player", page = {
        { "God mode", on = "XSetGodMode true", off = "XSetGodMode false" },
        { "Noclip", on = "XSetNoClipGSC true 2000", off = "XSetNoClipGSC false" },
        { "Noclip fast", on = "XSetNoClipGSC true 6000", off = "XSetNoClipGSC false" },
        { "Add money", cmd = "XAddMoneyToPlayer %s",
          values = { 1000, 10000, 50000, 100000, 1000000 } },
    } },
    { "Items", page = items },
    { "World", page = {
        { "Set hour", cmd = "XSetWeatherTime %s 0 0", values = hours, start = 13 },
        { "Weather (instant)", page = each("XForceWeather", weather) },
        { "Weather (gradual)", page = each("XSwitchToWeather", weather) },
        { "Start emission", cmd = "XStartEmission", confirm = true },
        { "Stop emission", cmd = "XStopEmission" },
        { "Kill all NPCs", cmd = "XKillThemAll", confirm = true },
    } },
    { "Teleport", page = {
        { "Zalissya", cmd = "XTeleportTo 404030 546800 650" },
        { "Rostok", cmd = "XTeleportTo 317400 415600 350" },
        { "Newbie Village", cmd = "XTeleportTo 447000 653350 -2700" },
        { "Garbage", cmd = "XTeleportTo 421200 411620 2150" },
        { "Cement Factory", cmd = "XTeleportTo 492050 372900 2200" },
    } },
}

if config.custom and #config.custom > 0 then
    local page = {}
    for _, entry in ipairs(config.custom) do
        page[#page + 1] = { entry[1], cmd = entry[2] }
    end
    root[#root + 1] = { "Custom", page = page }
end

return root

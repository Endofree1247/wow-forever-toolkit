-- OrgrimmarWritRoute: CratePacker.lua (автосборка Waylaid Crates из сумки кнопкой или макросом)
local _, ns = ...
local P = {}
ns.CratePacker = P

local globalBtn
local uiButtons = {}
local lastPackAttempt = nil

local function U() return ns.Util end

local function setButtonLabel(btn, total, first)
    if not btn or not btn._isUiBtn then return end
    if first and total > 0 then
        if btn._compact then
            btn:SetText(string.format("|cff66ff66Собрать (%d)|r", total))
        else
            btn:SetText(string.format("|cff66ff66Собрать ящик (%d)|r", total))
        end
    else
        btn:SetText(btn._compact and "Нет ящиков" or "Нет готовых ящиков")
    end
end

function P.FindFillableCrates()
    local util = U()
    if not util or not util.GetBagItemCount then return 0, nil, {} end
    local choices = (OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.crateVariantChoice) or {}
    local list = {}
    local totalPackable = 0

    for i = 1, #(ns.CRATES or {}) do
        local cr = ns.CRATES[i]
        local haveCrate = util.GetBagItemCount(cr.id)
        if haveCrate >= 1 then
            local variants = cr.b or {}
            local prefIdx = tonumber(choices[cr.id])
            local chosenMatID, chosenMatQty, chosenPackable = nil, 0, 0

            if prefIdx and variants[prefIdx] then
                local pair = variants[prefIdx]
                local haveMat = util.GetBagItemCount(pair[1])
                local can = math.floor(haveMat / math.max(1, pair[2]))
                if can >= 1 then
                    chosenMatID = pair[1]
                    chosenMatQty = pair[2]
                    chosenPackable = math.min(haveCrate, can)
                end
            end

            if not chosenMatID then
                for vi = 1, #variants do
                    local pair = variants[vi]
                    local haveMat = util.GetBagItemCount(pair[1])
                    local can = math.floor(haveMat / math.max(1, pair[2]))
                    if can >= 1 then
                        chosenMatID = pair[1]
                        chosenMatQty = pair[2]
                        chosenPackable = math.min(haveCrate, can)
                        break
                    end
                end
            end

            if chosenMatID and chosenPackable >= 1 then
                totalPackable = totalPackable + chosenPackable
                list[#list + 1] = {
                    crate = cr,
                    matID = chosenMatID,
                    matQty = chosenMatQty,
                    packable = chosenPackable,
                }
            end
        end
    end

    return totalPackable, list[1], list
end

function P.UpdateButtonAttribute(btn)
    if not btn then return end
    if InCombatLockdown and InCombatLockdown() then return end

    local total, first = P.FindFillableCrates()
    btn:SetAttribute("type", "macro")
    if first then
        btn:SetAttribute("macrotext", "/use item:" .. tostring(first.crate.id))
        btn._targetCrate = first
    else
        btn:SetAttribute("macrotext", "")
        btn._targetCrate = nil
    end
    setButtonLabel(btn, total, first)
end

local function onPreClick(self)
    P.UpdateButtonAttribute(self)
    if self._targetCrate then
        local t = self._targetCrate
        lastPackAttempt = {
            ts = GetTime(),
            crate = t.crate,
            matID = t.matID,
            matName = U().GetItemName(t.matID),
        }
    else
        print("|cffffd100Сборка ящиков:|r в сумке нет ящиков с полным комплектом содержимого.")
    end
end

function P.RefreshButtons()
    if InCombatLockdown and InCombatLockdown() then return end
    if globalBtn then P.UpdateButtonAttribute(globalBtn) end
    for i = 1, #uiButtons do
        P.UpdateButtonAttribute(uiButtons[i])
    end
end

function P.CreatePackButton(parent, width, height, compact)
    local b = CreateFrame("Button", nil, parent, "SecureActionButtonTemplate,UIPanelButtonTemplate")
    b:SetSize(width or 180, height or 24)
    b._isUiBtn = true
    b._compact = (compact == true)
    b:RegisterForClicks("AnyUp", "AnyDown")
    b:SetScript("PreClick", onPreClick)

    b:SetScript("OnEnter", function(self)
        local util = U()
        local total, _, list = P.FindFillableCrates()
        GameTooltip:SetOwner(self, "ANCHOR_TOP")
        GameTooltip:AddLine("Автосборка ящиков снабжения", 1, 0.82, 0)
        if total > 0 then
            GameTooltip:AddLine(string.format("Готово к упаковке в сумках: %d шт.", total), 0.4, 1, 0.4)
            for i = 1, math.min(#list, 8) do
                local e = list[i]
                GameTooltip:AddLine(string.format("• %s x%d  <-  %s x%d",
                    util.GetItemName(e.crate.id), e.packable, util.GetItemName(e.matID), e.matQty), 1, 1, 1, true)
            end
        else
            GameTooltip:AddLine("В сумках нет ящиков с полным содержимым.", 0.7, 0.7, 0.7)
            GameTooltip:AddLine("Если вещи в банке — заберите их в сумки.", 0.65, 0.85, 1)
        end
        GameTooltip:AddLine(" ")
        GameTooltip:AddLine("Макрос для панели: /click OrgrimmarWritRoutePackCrateBtn", 0.6, 0.85, 1)
        GameTooltip:Show()
    end)
    b:SetScript("OnLeave", function() GameTooltip:Hide() end)

    uiButtons[#uiButtons + 1] = b
    P.UpdateButtonAttribute(b)
    return b
end

function P.CreateOrPickupMacro()
    if InCombatLockdown and InCombatLockdown() then
        print("|cffff6666Нельзя создать макрос в бою!|r")
        return false
    end

    local macroName = "СборкаЯщиков"
    local macroIcon = "INV_Box_02"
    local macroBody = "/click OrgrimmarWritRoutePackCrateBtn"

    local idx = GetMacroIndexByName and GetMacroIndexByName(macroName) or 0
    if idx and idx > 0 then
        if EditMacro then
            pcall(EditMacro, idx, macroName, macroIcon, macroBody)
        end
    elseif CreateMacro then
        local ok, res = pcall(CreateMacro, macroName, macroIcon, macroBody, nil)
        if not ok or not res then
            pcall(CreateMacro, macroName, macroIcon, macroBody, true)
        end
    end

    if PickupMacro then
        pcall(PickupMacro, macroName)
    end
    print("|cffffd100Макрос «СборкаЯщиков» создан и взят на курсор!|r Перетащите на панель (жмёт /click OrgrimmarWritRoutePackCrateBtn).")
    return true
end

local function handlePackGossip()
    if not lastPackAttempt or (GetTime() - (lastPackAttempt.ts or 0)) > 3.0 then return end
    if IsShiftKeyDown and IsShiftKeyDown() then return end
    if not (C_GossipInfo and C_GossipInfo.GetOptions and C_GossipInfo.SelectOption) then return end

    local okOpts, opts = pcall(C_GossipInfo.GetOptions)
    if not okOpts or type(opts) ~= "table" or #opts == 0 then return end

    local targetName = type(lastPackAttempt.matName) == "string" and lastPackAttempt.matName:lower() or ""
    local util = U()

    -- 1. Точный выбор выбранного материала
    if targetName ~= "" then
        for i = 1, #opts do
            local opt = opts[i]
            if opt and opt.gossipOptionID and type(opt.name) == "string" and opt.name:lower():find(targetName, 1, true) then
                pcall(C_GossipInfo.SelectOption, opt.gossipOptionID)
                lastPackAttempt = nil
                return
            end
        end
    end

    -- 2. Иначе любой вариант из этого ящика, на который хватает материалов в сумке
    local cr = lastPackAttempt.crate
    for vi = 1, #(cr and cr.b or {}) do
        local pair = cr.b[vi]
        if util.GetBagItemCount(pair[1]) >= pair[2] then
            local candName = util.GetItemName(pair[1])
            local candLow = type(candName) == "string" and candName:lower() or ""
            if candLow ~= "" then
                for i = 1, #opts do
                    local opt = opts[i]
                    if opt and opt.gossipOptionID and type(opt.name) == "string" and opt.name:lower():find(candLow, 1, true) then
                        pcall(C_GossipInfo.SelectOption, opt.gossipOptionID)
                        lastPackAttempt = nil
                        return
                    end
                end
            end
        end
    end
end

function P.Init()
    if not globalBtn then
        globalBtn = CreateFrame("Button", "OrgrimmarWritRoutePackCrateBtn", UIParent, "SecureActionButtonTemplate")
        globalBtn:SetSize(1, 1)
        globalBtn:RegisterForClicks("AnyUp", "AnyDown")
        globalBtn:SetScript("PreClick", onPreClick)
    end
    P.RefreshButtons()

    local ev = CreateFrame("Frame")
    for _, e in ipairs({
        "GOSSIP_SHOW",
        "BAG_UPDATE_DELAYED",
        "PLAYER_REGEN_ENABLED",
        "UNIT_SPELLCAST_SUCCEEDED",
    }) do
        pcall(ev.RegisterEvent, ev, e)
    end

    ev:SetScript("OnEvent", function(_, event, arg1)
        if event == "GOSSIP_SHOW" then
            handlePackGossip()
        elseif event == "UNIT_SPELLCAST_SUCCEEDED" then
            if arg1 == "player" then P.RefreshButtons() end
        else
            P.RefreshButtons()
        end
    end)
end

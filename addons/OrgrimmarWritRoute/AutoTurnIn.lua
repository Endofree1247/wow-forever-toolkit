-- OrgrimmarWritRoute: AutoTurnIn.lua (безопасная активация свитков в сумке + авто-сдача ТОЛЬКО квестов маршрута)
local _, ns = ...
local T = {}
ns.AutoTurnIn = T

local npcBar
local pendingWrits = {}

local function U() return ns.Util end

local function isSecret(v)
    return issecretvalue and issecretvalue(v) or false
end

local function safeCall(fn, ...)
    if type(fn) ~= "function" then return nil end
    local ok, a, b = pcall(fn, ...)
    if ok then return a, b end
    return nil
end

local function isAutoEnabled()
    if IsShiftKeyDown and IsShiftKeyDown() then return false end
    return OrgrimmarWritRouteDB and (OrgrimmarWritRouteDB.autoTurnIn ~= false)
end

local function normName(s)
    if type(s) ~= "string" then return "" end
    return s:lower():gsub("[%s'%-%.,]", "")
end

local function findReadyWritsForNpc(npcName)
    local util = U()
    local targetNorm = normName(npcName)
    local matches = {}
    for qid, w in pairs(ns.WRITS or {}) do
        if not util.IsQuestCompleted(qid) and not util.IsQuestInLog(qid) then
            if util.GetItemCount(w.w) >= 1 then
                local wNorm = normName(w.nn)
                if targetNorm == "" or wNorm == targetNorm or targetNorm:find(wNorm, 1, true) or wNorm:find(targetNorm, 1, true) then
                    matches[#matches + 1] = w
                end
            end
        end
    end
    table.sort(matches, function(a, b) return a.q < b.q end)
    return matches
end

local function ensureNpcBar()
    if npcBar then return npcBar end
    local util = U()

    npcBar = util.CreateBox("OrgrimmarWritRouteNpcBar", UIParent)
    npcBar:SetSize(330, 56)
    npcBar:SetFrameStrata("DIALOG")
    util.ApplyDarkBackdrop(npcBar, 0.08, 0.07, 0.06, 0.96, 0.85, 0.68, 0.28)
    npcBar:Hide()

    npcBar.title = npcBar:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
    npcBar.title:SetPoint("TOPLEFT", 10, -7)
    npcBar.title:SetWidth(310)
    npcBar.title:SetJustifyH("LEFT")

    -- Настоящая SecureActionButton для безопасного юза предмета из сумки
    local secBtn = CreateFrame("Button", "OrgrimmarWritRouteUseWritBtn", npcBar, "SecureActionButtonTemplate,UIPanelButtonTemplate")
    secBtn:SetSize(310, 24)
    secBtn:SetPoint("BOTTOMLEFT", 10, 7)
    secBtn:RegisterForClicks("AnyUp", "AnyDown")
    secBtn:SetAttribute("type", "item")
    npcBar.secBtn = secBtn

    return npcBar
end

local function updateNpcBar()
    local gShown = _G.GossipFrame and _G.GossipFrame:IsShown()
    local qShown = _G.QuestFrame and _G.QuestFrame:IsShown()
    if not gShown and not qShown then
        if npcBar and not InCombatLockdown() then npcBar:Hide() end
        return
    end

    local npcName = safeCall(UnitName, "npc")
    if isSecret(npcName) then npcName = nil end
    if type(npcName) ~= "string" or npcName == "" then
        if npcBar and not InCombatLockdown() then npcBar:Hide() end
        return
    end

    pendingWrits = findReadyWritsForNpc(npcName)
    if #pendingWrits == 0 then
        if npcBar and not InCombatLockdown() then npcBar:Hide() end
        return
    end

    if InCombatLockdown() then return end

    local bar = ensureNpcBar()
    local first = pendingWrits[1]
    local anchor = gShown and _G.GossipFrame or _G.QuestFrame
    bar:ClearAllPoints()
    bar:SetPoint("BOTTOMLEFT", anchor, "TOPLEFT", 0, 4)

    bar.title:SetText(string.format("|cffffd100Найдены заказы для %s:|r %d шт. в сумке", npcName, #pendingWrits))
    bar.secBtn:SetAttribute("type", "item")
    bar.secBtn:SetAttribute("item", "item:" .. tostring(first.w))
    bar.secBtn:SetText(string.format("Активировать: %s (1/%d)", U().GetItemName(first.w), #pendingWrits))
    bar:Show()
end

local function tryAutoGossip()
    if not isAutoEnabled() then return end
    if not (C_GossipInfo and C_GossipInfo.GetActiveQuests and C_GossipInfo.SelectActiveQuest) then return end

    local active = safeCall(C_GossipInfo.GetActiveQuests)
    if type(active) == "table" then
        for _, q in ipairs(active) do
            local qid = q and q.questID
            if qid and ns.WRITS and ns.WRITS[qid] and q.isComplete == true then
                local w = ns.WRITS[qid]
                if w and U().GetItemCount(w.item) >= (w.qty or 1) then
                    pcall(C_GossipInfo.SelectActiveQuest, qid)
                    return
                end
            end
        end
    end

    if C_GossipInfo.GetAvailableQuests and C_GossipInfo.SelectAvailableQuest then
        local avail = safeCall(C_GossipInfo.GetAvailableQuests)
        if type(avail) == "table" then
            for _, q in ipairs(avail) do
                local qid = q and q.questID
                if qid and ns.WRITS and ns.WRITS[qid] then
                    pcall(C_GossipInfo.SelectAvailableQuest, qid)
                    return
                end
            end
        end
    end
end

function T.Init()
    local ev = CreateFrame("Frame")
    for _, e in ipairs({
        "GOSSIP_SHOW",
        "GOSSIP_CLOSED",
        "QUEST_DETAIL",
        "QUEST_PROGRESS",
        "QUEST_COMPLETE",
        "QUEST_FINISHED",
        "BAG_UPDATE_DELAYED",
    }) do
        pcall(ev.RegisterEvent, ev, e)
    end

    ev:SetScript("OnEvent", function(_, event)
        if event == "GOSSIP_CLOSED" or event == "QUEST_FINISHED" then
            if C_Timer and C_Timer.After then C_Timer.After(0.05, updateNpcBar) else updateNpcBar() end
            return
        end

        if event == "BAG_UPDATE_DELAYED" then
            if npcBar and npcBar:IsShown() then updateNpcBar() end
            return
        end

        if event == "GOSSIP_SHOW" then
            updateNpcBar()
            tryAutoGossip()
            return
        end

        if event == "QUEST_DETAIL" then
            updateNpcBar()
            if not isAutoEnabled() then return end
            local qid = safeCall(GetQuestID)
            if qid and not isSecret(qid) and ns.WRITS and ns.WRITS[qid] and AcceptQuest then
                pcall(AcceptQuest)
            end
            return
        end

        if event == "QUEST_PROGRESS" then
            updateNpcBar()
            if not isAutoEnabled() then return end
            local qid = safeCall(GetQuestID)
            if qid and not isSecret(qid) and ns.WRITS and ns.WRITS[qid] and IsQuestCompletable and CompleteQuest then
                local ok = safeCall(IsQuestCompletable)
                if ok == true then pcall(CompleteQuest) end
            end
            return
        end

        if event == "QUEST_COMPLETE" then
            updateNpcBar()
            if not isAutoEnabled() then return end
            local qid = safeCall(GetQuestID)
            if qid and not isSecret(qid) and ns.WRITS and ns.WRITS[qid] and GetQuestReward then
                local choices = safeCall(GetNumQuestChoices) or 0
                if type(choices) == "number" and choices <= 1 then
                    pcall(GetQuestReward, 1)
                end
            end
        end
    end)
end

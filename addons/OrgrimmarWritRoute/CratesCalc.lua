-- OrgrimmarWritRoute: CratesCalc.lua (калькулятор Ящиков снабжения и Поддельных накладных)
local _, ns = ...
local C = {}
ns.CratesCalc = C

local FAVOR_CURRENCY_ID = 3402
local FACTION_ID = 2587
local GOAL_STANDINGS = {
    { st = 5, name = "Дружелюбие", repFromNeutral = 3000 },
    { st = 6, name = "Уважение",   repFromNeutral = 9000 },
    { st = 7, name = "Почтение",   repFromNeutral = 21000 },
    { st = 8, name = "Превознес.", repFromNeutral = 42000 },
}
local TIER_CUM = { [4] = 0, [5] = 3000, [6] = 9000, [7] = 21000, [8] = 42000 }

local goalStanding = 7 -- По умолчанию цель: Почтение
local receiptGoldPer50 = 2 -- Ориентировочная доплата золотом за 1 накладную (+ТО)
local uiPanel

local function U() return ns.Util end

local function safeCall(fn, ...)
    if type(fn) ~= "function" then return nil end
    local ok, a = pcall(fn, ...)
    if ok then return a end
    return nil
end

local function isSecret(v)
    return issecretvalue and issecretvalue(v) or false
end

local function getMerchantFavor()
    if C_CurrencyInfo and C_CurrencyInfo.GetCurrencyInfo then
        local info = safeCall(C_CurrencyInfo.GetCurrencyInfo, FAVOR_CURRENCY_ID)
        if type(info) == "table" and info.quantity and not isSecret(info.quantity) then
            return tonumber(info.quantity) or 0
        end
    end
    if GetCurrencyInfo then
        local _, qty = pcall(GetCurrencyInfo, FAVOR_CURRENCY_ID)
        if type(qty) == "number" and not isSecret(qty) then return qty end
    end
    return 0
end

local function computeMissingRepToGoal(targetSt)
    local _, st, curInTier, _ = U().GetFactionStanding()
    local curSt = st or 4
    local curCum = (TIER_CUM[curSt] or 0) + (curInTier or 0)
    local targetCum = TIER_CUM[targetSt] or 21000
    return math.max(0, targetCum - curCum), curSt, curInTier or 0
end

local function bestBundleForCrate(crate)
    if ns.Auction and ns.Auction.GetCrateBundleChoice then
        local bestItem, bestQty, bestUnit, bestTotal = ns.Auction.GetCrateBundleChoice(crate)
        if bestItem then return bestItem, bestQty, bestUnit, bestTotal end
    end
    local bestItem, bestQty, bestUnit, bestTotal = nil, 0, nil, nil
    for i = 1, #(crate.b or {}) do
        local pair = crate.b[i]
        local itemID, qty = pair[1], pair[2]
        local p = (ns.Auction and ns.Auction.GetEstimatedPrice) and ns.Auction.GetEstimatedPrice(itemID) or nil
        local total = p and (p * qty) or nil
        if total and (not bestTotal or total < bestTotal) then
            bestTotal = total
            bestUnit = p
            bestItem = itemID
            bestQty = qty
        end
    end
    if not bestItem and crate.b and crate.b[1] then
        bestItem = crate.b[1][1]
        bestQty = crate.b[1][2]
    end
    return bestItem, bestQty, bestUnit, bestTotal
end

function C.BuildPanel(parent)
    if uiPanel then return uiPanel end
    local util = U()

    uiPanel = CreateFrame("Frame", nil, parent)
    uiPanel:SetPoint("TOPLEFT", 14, -104)
    uiPanel:SetPoint("BOTTOMRIGHT", -14, 10)
    uiPanel:Hide()

    -- Summary Comparison Box
    local topBox = util.CreateBox(nil, uiPanel)
    topBox:SetPoint("TOPLEFT", 0, 0)
    topBox:SetSize(732, 106)
    util.ApplyDarkBackdrop(topBox, 0.06, 0.05, 0.04, 0.92, 0.65, 0.50, 0.22)

    uiPanel.lblTop1 = topBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    uiPanel.lblTop1:SetPoint("TOPLEFT", 10, -8)
    uiPanel.lblTop1:SetWidth(430)
    uiPanel.lblTop1:SetJustifyH("LEFT")

    uiPanel.lblTop2 = topBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    uiPanel.lblTop2:SetPoint("TOPLEFT", 10, -26)
    uiPanel.lblTop2:SetWidth(712)
    uiPanel.lblTop2:SetJustifyH("LEFT")

    uiPanel.lblTop3 = topBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    uiPanel.lblTop3:SetPoint("TOPLEFT", 10, -44)
    uiPanel.lblTop3:SetWidth(712)
    uiPanel.lblTop3:SetJustifyH("LEFT")

    uiPanel.lblTop4 = topBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    uiPanel.lblTop4:SetPoint("TOPLEFT", 10, -62)
    uiPanel.lblTop4:SetWidth(712)
    uiPanel.lblTop4:SetJustifyH("LEFT")

    -- Goal buttons top-right
    uiPanel.goalBtns = {}
    local gx = 412
    for i = 1, #GOAL_STANDINGS do
        local gs = GOAL_STANDINGS[i]
        local b = util.CreateGoldButton(topBox, 76, 20, gs.name)
        b:SetPoint("TOPLEFT", gx, -5)
        b:SetScript("OnClick", function()
            goalStanding = gs.st
            C.Refresh()
        end)
        uiPanel.goalBtns[gs.st] = b
        gx = gx + 79
    end

    local btnKurvelk = util.CreateGoldButton(topBox, 210, 22, "Метка: Kurvelk (Накладные)")
    btnKurvelk:SetPoint("BOTTOMLEFT", 10, 6)
    btnKurvelk:SetScript("OnClick", function()
        -- Kurvelk Shadowhoof чуть южнее лагеря Докими в Степях
        ns.MapPin.Set(1413, 0.500, 0.302, "Kurvelk Shadowhoof (Поддельные накладные)")
    end)

    local btnDokimi = util.CreateGoldButton(topBox, 198, 22, "Метка: Докими (Сдача ящиков)")
    btnDokimi:SetPoint("BOTTOMLEFT", 228, 6)
    btnDokimi:SetScript("OnClick", function()
        ns.MapPin.Set(1413, 0.496, 0.294, "Dokimi (Сдача Waylaid Crates)")
    end)

    local lblHint = topBox:CreateFontString(nil, "OVERLAY", "GameFontDisableSmall")
    lblHint:SetPoint("BOTTOMRIGHT", -10, 11)
    lblHint:SetText("Накладные открываются с Дружелюбия (+50 реп./шт. без лимита)")

    -- Auto-Assembly & AH Quick-Bar
    local packBar = util.CreateBox(nil, uiPanel)
    packBar:SetPoint("TOPLEFT", 0, -110)
    packBar:SetSize(732, 34)
    util.ApplyDarkBackdrop(packBar, 0.07, 0.08, 0.06, 0.92, 0.50, 0.72, 0.42)

    if ns.CratePacker and ns.CratePacker.CreatePackButton then
        uiPanel.btnPackCrate = ns.CratePacker.CreatePackButton(packBar, 210, 24, false)
        uiPanel.btnPackCrate:SetPoint("LEFT", 8, 0)
    end

    local btnMacro = util.CreateGoldButton(packBar, 158, 24, "Макрос на панель")
    btnMacro:SetPoint("LEFT", 224, 0)
    btnMacro:SetScript("OnClick", function()
        if ns.CratePacker and ns.CratePacker.CreateOrPickupMacro then
            ns.CratePacker.CreateOrPickupMacro()
        end
    end)

    local btnBuyAH = util.CreateGoldButton(packBar, 162, 24, "Купить ящики на АХ")
    btnBuyAH:SetPoint("LEFT", 388, 0)
    btnBuyAH:SetScript("OnClick", function()
        if ns.Auction and ns.Auction.Show then ns.Auction.Show("CRATES") end
    end)

    local lblPackHint = packBar:CreateFontString(nil, "OVERLAY", "GameFontDisableSmall")
    lblPackHint:SetPoint("RIGHT", -10, 0)
    lblPackHint:SetText("1 клик = 1 ящик")

    -- Crates List
    local listBox = util.CreateBox(nil, uiPanel)
    listBox:SetPoint("TOPLEFT", 0, -148)
    listBox:SetPoint("BOTTOMRIGHT", 0, 0)
    util.ApplyDarkBackdrop(listBox, 0.05, 0.04, 0.04, 0.9, 0.45, 0.36, 0.2)

    local sf = CreateFrame("ScrollFrame", "OrgrimmarWritRouteCratesScroll", listBox, "UIPanelScrollFrameTemplate")
    sf:SetPoint("TOPLEFT", 6, -6)
    sf:SetPoint("BOTTOMRIGHT", -26, 6)

    local child = CreateFrame("Frame", nil, sf)
    child:SetSize(700, 10)
    sf:SetScrollChild(child)
    uiPanel.child = child
    uiPanel.rows = {}

    return uiPanel
end

function C.Refresh()
    if not uiPanel or not uiPanel:IsShown() then return end
    local util = U()
    if ns.CratePacker and ns.CratePacker.RefreshButtons then
        ns.CratePacker.RefreshButtons()
    end

    for stId, b in pairs(uiPanel.goalBtns) do
        if stId == goalStanding then b:LockHighlight() else b:UnlockHighlight() end
    end

    local favor = getMerchantFavor()
    local needRep, curSt, _ = computeMissingRepToGoal(goalStanding)

    -- Подсчёт доступной реп. с несданных свитков до 49 ур.
    local safeWritsCnt, safeWritsRep, safeWritsCost = 0, 0, 0
    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        if not st.isHigh then
            for zi = 1, #(st.zones or {}) do
                local z = st.zones[zi]
                for pi = 1, #(z.stops or {}) do
                    for qi = 1, #(z.stops[pi].q or {}) do
                        local w = ns.WRITS[z.stops[pi].q[qi]]
                        if w and not util.IsQuestCompleted(w.q) then
                            safeWritsCnt = safeWritsCnt + 1
                            safeWritsRep = safeWritsRep + (w.rep or 0)
                            local est = (ns.Auction and ns.Auction.GetBundleEstimate) and ns.Auction.GetBundleEstimate(w) or 0
                            safeWritsCost = safeWritsCost + (est or 0)
                        end
                    end
                end
            end
        end
    end

    local goalLabel = "Уважение"
    for i = 1, #GOAL_STANDINGS do
        if GOAL_STANDINGS[i].st == goalStanding then goalLabel = GOAL_STANDINGS[i].name break end
    end

    uiPanel.lblTop1:SetText(string.format(
        "|cffffd100Валюта (ТО):|r |cff66ff66%d|r   •   До «%s» не хватает: |cffffcc44%d реп.|r",
        favor, goalLabel, needRep))

    uiPanel.lblTop2:SetText(string.format(
        "|cff66ccff1) Одноразовые свитки (до 49 ур.):|r осталось %d шт. (+%d реп.) • Оценка АХ: %s",
        safeWritsCnt, safeWritsRep, (ns.Auction and ns.Auction.FormatCoins) and ns.Auction.FormatCoins(safeWritsCost) or "?"))

    local receiptsNeed = math.ceil(needRep / 50)
    local afterWritsNeed = math.max(0, needRep - safeWritsRep)
    local afterWritsReceipts = math.ceil(afterWritsNeed / 50)
    local lockNote = (curSt < 5) and "|cffff6644(сначала Дружелюбие!)|r" or "|cff66ff66(доступно)|r"
    uiPanel.lblTop3:SetText(string.format(
        "|cffffaa442) Поддельные накладные (по 50 реп.):|r прямо сейчас надо |cffffd100%d шт.|r %s  •  После свитков: |cff66ff66%d шт.|r",
        receiptsNeed, lockNote, afterWritsReceipts))

    uiPanel.lblTop4:SetText(
        "|cff66ff663) Ящики снабжения (Waylaid Crates):|r ниже показан самый дешёвый вариант наполнения для каждого ящика:")

    local lvl = util.GetPlayerLevel()
    local onlyLow = OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.onlyMyLevel
    local visibleCrates = {}
    for i = 1, #(ns.CRATES or {}) do
        local cr = ns.CRATES[i]
        if (not onlyLow) or (cr.l <= math.max(lvl, 35)) then
            visibleCrates[#visibleCrates + 1] = cr
        end
    end

    for i = 1, #uiPanel.rows do uiPanel.rows[i]:Hide() end

    local cy = 0
    for i = 1, #visibleCrates do
        local cr = visibleCrates[i]
        local row = uiPanel.rows[i]
        if not row then
            row = CreateFrame("Frame", nil, uiPanel.child)
            row:SetSize(696, 36)
            row.bg = row:CreateTexture(nil, "BACKGROUND")
            row.bg:SetAllPoints()

            row.l1 = row:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
            row.l1:SetPoint("TOPLEFT", 8, -4)
            row.l1:SetWidth(568)
            row.l1:SetJustifyH("LEFT")
            if row.l1.SetWordWrap then row.l1:SetWordWrap(false) end

            row.l2 = row:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
            row.l2:SetPoint("TOPLEFT", 8, -19)
            row.l2:SetWidth(568)
            row.l2:SetJustifyH("LEFT")
            if row.l2.SetWordWrap then row.l2:SetWordWrap(false) end

            row.btnAH = util.CreateGoldButton(row, 108, 24, "Купить компл.")
            row.btnAH:SetPoint("RIGHT", -6, 0)

            uiPanel.rows[i] = row
        end
        row:ClearAllPoints()
        row:SetPoint("TOPLEFT", 0, -cy)

        local haveCrate = util.GetItemCount(cr.id)
        local bestItem, bestQty, _, bestTotal = bestBundleForCrate(cr)
        local haveBest = bestItem and util.GetItemCount(bestItem) or 0
        row.bg:SetColorTexture(haveCrate > 0 and 0.08 or 0.12, haveCrate > 0 and 0.16 or 0.10, 0.09, 0.88)

        local qCol = (cr.q == 2) and "|cff33ff33" or "|cffffffff"
        local bagTag = (haveCrate > 0) and string.format("|cff66ff66[В сумке: %d]|r", haveCrate) or "|cff888888[0 в сумке]|r"
        row.l1:SetText(string.format("%s%s|r  (Ур. %d+, Т%d -> |cffffd100+%d ТО|r)  %s",
            qCol, util.GetItemName(cr.id), cr.l, cr.t, cr.f, bagTag))

        local priceStr = (ns.Auction and ns.Auction.FormatCoins) and ns.Auction.FormatCoins(bestTotal) or "?"
        local perFavor = (bestTotal and cr.f > 0) and ns.Auction.FormatCoins(bestTotal / cr.f) or "?"
        local matName = bestItem and util.GetItemName(bestItem) or "?"
        local matCol = (haveBest >= (bestQty or 1)) and "|cff66ff66" or "|cffffbb33"
        row.l2:SetText(string.format("Дешевле всего: %s%s x%d (%d/%d)|r  •  Цена: %s  (%s / 1 ТО)",
            matCol, matName, bestQty or 1, haveBest, bestQty or 1, priceStr, perFavor))

        row.btnAH:SetScript("OnClick", function()
            if ns.Auction and ns.Auction.Show then
                ns.Auction.Show("CRATES")
                if ns.Auction.IsAHOpen and ns.Auction.IsAHOpen() and ns.Auction.StartCrateBundleBuy then
                    ns.Auction.StartCrateBundleBuy(cr)
                end
            end
        end)

        row:Show()
        cy = cy + 38
    end
    uiPanel.child:SetHeight(math.max(10, cy))
end

-- OrgrimmarWritRoute: Hud.lua (компактный мини-трекер под миникартой: куда сейчас едем и зачем)
local _, ns = ...
local H = {}
ns.Hud = H

local hudFrame
local currentData -- { entry, stepNum, totalSteps, stageId }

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

local function applyPosition()
    if not hudFrame then return end
    hudFrame:ClearAllPoints()
    local saved = OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.hudPos
    if type(saved) == "table" and saved.point and saved.x and saved.y then
        hudFrame:SetPoint(saved.point, UIParent, saved.relPoint or saved.point, saved.x, saved.y)
        return
    end
    local anchor = _G.MinimapCluster or _G.Minimap
    if anchor and anchor:IsShown() then
        hudFrame:SetPoint("TOP", anchor, "BOTTOM", 0, -14)
    else
        hudFrame:SetPoint("TOPRIGHT", UIParent, "TOPRIGHT", -24, -220)
    end
end

function H.ResetPosition()
    if OrgrimmarWritRouteDB then OrgrimmarWritRouteDB.hudPos = nil end
    applyPosition()
end

local function buildHud()
    if hudFrame then return end
    local util = U()

    hudFrame = util.CreateBox("OrgrimmarWritRouteHud", UIParent)
    hudFrame:SetSize(274, 128)
    hudFrame:SetFrameStrata("MEDIUM")
    hudFrame:EnableMouse(true)
    hudFrame:SetMovable(true)
    hudFrame:SetClampedToScreen(true)
    hudFrame:RegisterForDrag("LeftButton")
    hudFrame:SetScript("OnDragStart", function(self) self:StartMoving() end)
    hudFrame:SetScript("OnDragStop", function(self)
        self:StopMovingOrSizing()
        local pt, _, relPt, x, y = self:GetPoint(1)
        if pt and x and y and OrgrimmarWritRouteDB then
            OrgrimmarWritRouteDB.hudPos = { point = pt, relPoint = relPt or pt, x = x, y = y }
        end
    end)
    util.ApplyDarkBackdrop(hudFrame, 0.06, 0.05, 0.04, 0.90, 0.78, 0.62, 0.28)
    applyPosition()

    local close = CreateFrame("Button", nil, hudFrame, "UIPanelCloseButton")
    close:SetSize(20, 20)
    close:SetPoint("TOPRIGHT", -2, -2)
    close:SetScript("OnClick", function()
        H.SetVisible(false)
    end)

    hudFrame.hdr = hudFrame:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
    hudFrame.hdr:SetPoint("TOPLEFT", 9, -7)
    hudFrame.hdr:SetWidth(238)
    hudFrame.hdr:SetJustifyH("LEFT")
    if hudFrame.hdr.SetWordWrap then hudFrame.hdr:SetWordWrap(false) end
    if hudFrame.hdr.SetMaxLines then hudFrame.hdr:SetMaxLines(1) end

    hudFrame.lineWhere = hudFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    hudFrame.lineWhere:SetPoint("TOPLEFT", 9, -25)
    hudFrame.lineWhere:SetWidth(256)
    hudFrame.lineWhere:SetJustifyH("LEFT")

    hudFrame.lineWhy = hudFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    hudFrame.lineWhy:SetPoint("TOPLEFT", 9, -52)
    hudFrame.lineWhy:SetWidth(256)
    hudFrame.lineWhy:SetJustifyH("LEFT")

    hudFrame.lineBags = hudFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    hudFrame.lineBags:SetPoint("TOPLEFT", 9, -78)
    hudFrame.lineBags:SetWidth(256)
    hudFrame.lineBags:SetJustifyH("LEFT")

    -- 5 micro action buttons (bottom)
    local btnPin = util.CreateGoldButton(hudFrame, 48, 20, "Метка")
    btnPin:SetPoint("BOTTOMLEFT", 6, 6)
    btnPin:SetScript("OnClick", function()
        if not currentData or not currentData.entry then return end
        local e = currentData.entry
        ns.MapPin.Set(e.m or (e.stop and e.stop.m), e.x or (e.stop and e.stop.x), e.y or (e.stop and e.stop.y), e.nn or (e.stop and e.stop.nn))
    end)

    local btnNext = util.CreateGoldButton(hudFrame, 54, 20, "След.")
    btnNext:SetPoint("BOTTOMLEFT", 57, 6)
    btnNext:SetScript("OnClick", function()
        if ns.SelectNextStop then ns.SelectNextStop() end
    end)

    local btnSkip = util.CreateGoldButton(hudFrame, 52, 20, "Скип")
    btnSkip:SetPoint("BOTTOMLEFT", 114, 6)
    btnSkip:SetScript("OnClick", function()
        if ns.SkipCurrentHudStop then ns.SkipCurrentHudStop() end
    end)
    btnSkip:SetScript("OnEnter", function(self)
        GameTooltip:SetOwner(self, "ANCHOR_TOP")
        GameTooltip:AddLine("Скип навсегда", 1, 0.82, 0)
        GameTooltip:AddLine("Убирает все заказы этой точки в «4. Пропущено» и переходит к следующей.", 1, 1, 1, true)
        GameTooltip:Show()
    end)
    btnSkip:SetScript("OnLeave", function() GameTooltip:Hide() end)

    local btnAH = util.CreateGoldButton(hudFrame, 36, 20, "АХ")
    btnAH:SetPoint("BOTTOMLEFT", 169, 6)
    btnAH:SetScript("OnClick", function()
        if ns.Auction and ns.Auction.Show then ns.Auction.Show("PLAN") end
    end)

    local btnMain = util.CreateGoldButton(hudFrame, 54, 20, "Окно")
    btnMain:SetPoint("BOTTOMRIGHT", -6, 6)
    btnMain:SetScript("OnClick", function()
        if OrgrimmarWritRoute_Toggle then OrgrimmarWritRoute_Toggle() end
    end)

    hudFrame:SetScript("OnEnter", function()
        if not currentData or not currentData.entry then return end
        local e = currentData.entry
        GameTooltip:SetOwner(hudFrame, "ANCHOR_LEFT")
        if e.kind == "intro" then
            GameTooltip:AddLine(e.intro.name, 1, 0.82, 0)
            GameTooltip:AddLine(e.intro.npc .. " (49.6, 29.4)", 0.4, 0.8, 1)
            GameTooltip:AddLine(e.intro.desc, 1, 1, 1, true)
        elseif e.stop then
            local stop = e.stop
            GameTooltip:AddLine(string.format("%s — %s (%.1f, %.1f)", e.zone.name, stop.nn, stop.x * 100, stop.y * 100), 1, 0.82, 0)
            GameTooltip:AddLine("Как добраться: " .. tostring(e.zone.travel), 0.75, 0.88, 1, true)
            GameTooltip:AddLine(" ")
            GameTooltip:AddLine("Заказы в этой точке:", 1, 0.82, 0)
            for i = 1, #(stop.q or {}) do
                local qid = stop.q[i]
                local w = ns.WRITS[qid]
                if w and not util.IsQuestCompleted(qid) and not util.IsSkipped(qid) then
                    local hw = util.GetItemCount(w.w)
                    local hi = util.GetItemCount(w.item)
                    local ni = w.qty or 1
                    local tag = (hw >= 1 and hi >= ni) and "|cff66ff66[Готов]|r" or "|cffffaa33[Нет в сумке]|r"
                    GameTooltip:AddLine(string.format("• %s -> %s (%d/%d) +%d реп. %s",
                        util.GetItemName(w.w), util.GetItemName(w.item), hi, ni, w.rep or 0, tag), 1, 1, 1, true)
                end
            end
        end
        GameTooltip:AddLine(" ")
        GameTooltip:AddLine("Перетащите окно ЛКМ, чтобы подвинуть • /маршрут сброс", 0.6, 0.6, 0.6)
        GameTooltip:Show()
    end)
    hudFrame:SetScript("OnLeave", function() GameTooltip:Hide() end)
end

function H.Refresh(entry, stepNum, totalSteps, stageId)
    if not hudFrame then return end
    if OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.showHud == false then
        hudFrame:Hide()
        return
    end

    if not entry and ns.GetActiveStopForHud then
        entry, stepNum, totalSteps, stageId = ns.GetActiveStopForHud()
    end
    currentData = { entry = entry, stepNum = stepNum or 0, totalSteps = totalSteps or 0, stageId = stageId or 1 }
    hudFrame:Show()

    local util = U()
    if not entry then
        hudFrame.hdr:SetText("|cffffd100Куда сейчас:|r |cff66ff66Этап закрыт|r")
        hudFrame.lineWhere:SetText("В этом этапе все доступные точки сданы!")
        hudFrame.lineWhy:SetText("|cffffd100Действие:|r нажмите «След. ->» ниже")
        hudFrame.lineBags:SetText("Откроет следующий этап маршрута от Оргриммара")
        return
    end

    local stageTxt = (stageId == 0) and "Старт" or ("Этап " .. tostring(stageId))
    local stepTxt = (totalSteps and totalSteps > 0) and string.format("#%d/%d", stepNum or 1, totalSteps) or ""
    hudFrame.hdr:SetText(string.format("|cffffd100Куда сейчас:|r |cffaaaaaa%s %s|r", stageTxt, stepTxt))

    if entry.kind == "intro" then
        local intro = entry.intro
        hudFrame.lineWhere:SetText(string.format("|cff33ff66Степи (49.6, 29.4)|r — %s", intro.npc))
        hudFrame.lineWhy:SetText(string.format("|cffffd100Зачем:|r %s (|cff66ff66+%d реп.|r)", intro.name, intro.rep))
        hudFrame.lineBags:SetText("|cff66ccffЗападнее Перекрёстка от Оргриммара|r")
        return
    end

    local stop = entry.stop
    local zone = entry.zone
    local pMap = (C_Map and C_Map.GetBestMapForUnit) and safeCall(C_Map.GetBestMapForUnit, "player") or nil
    if isSecret(pMap) then pMap = nil end
    local hereTag = (pMap and stop.m and pMap == stop.m) and " |cff33ff66[ВЫ ТУТ]|r" or ""

    hudFrame.lineWhere:SetText(string.format("|cff66ccff%s|r — |cffffffff%s|r (%.0f, %.0f)%s",
        zone.name, stop.nn, stop.x * 100, stop.y * 100, hereTag))

    local writsHave, itemsHave, mailExtra, rem, repSum = 0, 0, 0, 0, 0
    for i = 1, #(stop.q or {}) do
        local qid = stop.q[i]
        local w = ns.WRITS[qid]
        if w and not util.IsQuestCompleted(qid) and not util.IsSkipped(qid) then
            rem = rem + 1
            repSum = repSum + (w.rep or 0)
            local hw = util.GetItemCount(w.w)
            local hi = util.GetItemCount(w.item)
            local mw = util.GetPendingMailCount and util.GetPendingMailCount(w.w) or 0
            local mi = util.GetPendingMailCount and util.GetPendingMailCount(w.item) or 0
            if hw >= 1 then writsHave = writsHave + 1 elseif mw >= 1 then mailExtra = mailExtra + 1 end
            if hi >= (w.qty or 1) then itemsHave = itemsHave + 1 elseif (hi + mi) >= (w.qty or 1) then mailExtra = mailExtra + 1 end
        end
    end

    local jackpotStr = (rem >= 3) and string.format(" |cff33ff66(%dв1!)|r", rem) or ""
    hudFrame.lineWhy:SetText(string.format("|cffffd100Зачем:|r сдать |cffffffff%d зак.|r (|cff66ff66+%d реп.|r)%s", rem, repSum, jackpotStr))

    if rem > 0 and writsHave == rem and itemsHave == rem then
        hudFrame.lineBags:SetText(string.format("|cff33ff66[OK] ВСЁ В СУМКЕ (%d/%d) — можно сдавать!|r", rem, rem))
    else
        local wCol = (writsHave >= rem) and "|cff66ff66" or "|cffff6666"
        local iCol = (itemsHave >= rem) and "|cff66ff66" or "|cffffbb33"
        local mailTag = (mailExtra > 0) and string.format(" |cff66ccff(+%d почта)|r", mailExtra) or ""
        hudFrame.lineBags:SetText(string.format("Свитки: %s%d/%d|r • Наполн.: %s%d/%d|r%s",
            wCol, writsHave, rem, iCol, itemsHave, rem, mailTag))
    end
end

function H.SetVisible(show)
    if OrgrimmarWritRouteDB then OrgrimmarWritRouteDB.showHud = show and true or false end
    buildHud()
    if show then
        H.Refresh()
    elseif hudFrame then
        hudFrame:Hide()
    end
    if ns.Util and ns.Util.RefreshAll then ns.Util.RefreshAll() end
end

function H.Toggle()
    local cur = not (OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.showHud == false)
    H.SetVisible(not cur)
end

function H.Init()
    buildHud()
    local show = not (OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.showHud == false)
    if show then
        H.Refresh()
    else
        hudFrame:Hide()
    end
end

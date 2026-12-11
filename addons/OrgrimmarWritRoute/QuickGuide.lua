-- OrgrimmarWritRoute: QuickGuide.lua (пошаговый гайд новичка 0 -> 1 -> 2 -> 3)
local _, ns = ...
local Q = {}
ns.QuickGuide = Q

-- 3 ближайших к Оргриммару заказа в Ясеневом лесу (Cowardly Peon x2 у 78.5, 68.9 и Grembly x1 у 82.1, 51.0)
Q.STARTER_WRITS = { 94222, 94249, 94231 }

local guideUI = nil

local function U() return ns.Util end

local function getCharKey()
    local name = UnitName and UnitName("player") or "Player"
    local realm = GetRealmName and GetRealmName() or "Realm"
    return tostring(name) .. "-" .. tostring(realm)
end

local function ensureGuideDB()
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if type(OrgrimmarWritRouteDB.charGuideSteps) ~= "table" then OrgrimmarWritRouteDB.charGuideSteps = {} end
    if type(OrgrimmarWritRouteDB.charGuideDone) ~= "table" then OrgrimmarWritRouteDB.charGuideDone = {} end
    local key = getCharKey()
    if type(OrgrimmarWritRouteDB.charGuideSteps[key]) ~= "table" then
        OrgrimmarWritRouteDB.charGuideSteps[key] = {}
    end
    return key
end

function Q.IsGuideDone()
    local key = ensureGuideDB()
    return OrgrimmarWritRouteDB.charGuideDone[key] == true
end

function Q.SetGuideDone(done)
    local key = ensureGuideDB()
    OrgrimmarWritRouteDB.charGuideDone[key] = (done == true)
end

function Q.IsStepDone(stepIdx)
    local key = ensureGuideDB()
    return OrgrimmarWritRouteDB.charGuideSteps[key][stepIdx] == true
end

function Q.SetStepDone(stepIdx, val)
    local key = ensureGuideDB()
    OrgrimmarWritRouteDB.charGuideSteps[key][stepIdx] = (val == true)
end

local function createStepCheck(parent, anchorFrame, offsetX, labelText, onClick)
    local cb = CreateFrame("CheckButton", nil, parent, "UICheckButtonTemplate")
    cb:SetSize(22, 22)
    cb:SetPoint("LEFT", anchorFrame, "RIGHT", offsetX, 0)
    local fs = cb:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    fs:SetPoint("LEFT", cb, "RIGHT", 2, 0)
    fs:SetText(labelText)
    cb:SetScript("OnClick", function(self)
        onClick(self:GetChecked() and true or false)
        Q.Refresh()
    end)
    return cb
end

local function makeCard(scrollChild, y, h, titleText, bodyText)
    local util = U()
    local card = CreateFrame("Frame", nil, scrollChild)
    card:SetSize(698, h)
    card:SetPoint("TOPLEFT", scrollChild, "TOPLEFT", 0, -y)
    util.ApplyDarkBackdrop(card, 0.08, 0.08, 0.10, 0.92, 0.55, 0.45, 0.20)

    local hdr = card:CreateFontString(nil, "OVERLAY", "GameFontNormal")
    hdr:SetPoint("TOPLEFT", 12, -10)
    hdr:SetWidth(674)
    hdr:SetJustifyH("LEFT")
    hdr:SetText(titleText)

    local body = card:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    body:SetPoint("TOPLEFT", 12, -29)
    body:SetWidth(674)
    body:SetJustifyH("LEFT")
    body:SetText(bodyText)

    return card, hdr, body
end

function Q.Build(parentFrame, onGoToFullRoute)
    if guideUI or not parentFrame then return end
    local util = U()

    local sf = CreateFrame("ScrollFrame", "OrgrimmarWritRouteQuickGuideScroll", parentFrame, "UIPanelScrollFrameTemplate")
    sf:SetPoint("TOPLEFT", 0, 0)
    sf:SetPoint("BOTTOMRIGHT", -24, 0)

    local child = CreateFrame("Frame", nil, sf)
    child:SetWidth(700)
    sf:SetScrollChild(child)

    local banner = child:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    banner:SetPoint("TOPLEFT", 2, -2)
    banner:SetWidth(694)
    banner:SetJustifyH("LEFT")
    banner:SetText("|cff66ccffБыстрый старт репутации у Торговцев (+9000 реп. + 55 ТО):|r двигайтесь сверху вниз 0 -> 1 -> 2 -> 3.")

    local y = 24

    -- Шаг 0
    local c0 = makeCard(
        child, y, 134,
        "|cffffd100Шаг 0 — Первый ящик и бумажка в Степи («Ярлык доставки»)|r",
        "Купите ящик и наполнение, подойдите к аукциону и ПРОСПАМЬТЕ кнопку покупки — просто клик-клик-клик (игра не позволяет полностью авто-покупку). Затем соберите ящик и сдайте, чтобы получить бумажку, которая отправит вас в Степи к Докими (49.6, 29.4)."
    )
    local lblStep0 = c0:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
    lblStep0:SetPoint("TOPLEFT", 12, -74)
    lblStep0:SetWidth(674)
    lblStep0:SetJustifyH("LEFT")
    util.SetSingleLine(lblStep0)

    local b0Buy = util.CreateGoldButton(c0, 184, 24, "Купить 1 ящик (клик-клик)")
    b0Buy:SetPoint("BOTTOMLEFT", 12, 10)
    b0Buy:SetScript("OnClick", function()
        if ns.Auction and ns.Auction.StartQuickCheapestCrates then
            ns.Auction.StartQuickCheapestCrates(1)
        end
    end)

    local b0Pack = util.CreateGoldButton(c0, 126, 24, "Макрос сборки")
    b0Pack:SetPoint("LEFT", b0Buy, "RIGHT", 6, 0)
    b0Pack:SetScript("OnClick", function()
        if ns.CratePacker and ns.CratePacker.CreateOrPickupMacro then
            ns.CratePacker.CreateOrPickupMacro()
        end
    end)

    local b0Pin = util.CreateGoldButton(c0, 126, 24, "Метка: Докими")
    b0Pin:SetPoint("LEFT", b0Pack, "RIGHT", 6, 0)
    b0Pin:SetScript("OnClick", function()
        if ns.MapPin and ns.MapPin.Set then
            ns.MapPin.Set(1413, 0.496, 0.294, "Dokimi — Степи (49.6, 29.4)")
        end
    end)

    local chk0 = createStepCheck(c0, b0Pin, 12, "Готово", function(v) Q.SetStepDone(0, v) end)
    y = y + 142

    -- Шаг 1
    local c1 = makeCard(
        child, y, 124,
        "|cffffd100Шаг 1 — Квест у Докими: 2 самых дешёвых ящика («Вы приняты!»)|r",
        "Сначала возьмите квест у Докими в Степях и купите 2 самых дешёвых ящика с наполнением. Подойдите к ауку и ПРОСПАМЬТЕ кнопку покупки (клик-клик-клик), потому что аддон не может кликать подтверждение за вас. Это потребуется для первого квеста."
    )
    local lblStep1 = c1:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
    lblStep1:SetPoint("TOPLEFT", 12, -66)
    lblStep1:SetWidth(674)
    lblStep1:SetJustifyH("LEFT")
    util.SetSingleLine(lblStep1)

    local b1Buy = util.CreateGoldButton(c1, 214, 24, "Купить 2 дешёвых ящика (клик-клик)")
    b1Buy:SetPoint("BOTTOMLEFT", 12, 10)
    b1Buy:SetScript("OnClick", function()
        if ns.Auction and ns.Auction.StartQuickCheapestCrates then
            ns.Auction.StartQuickCheapestCrates(2)
        end
    end)

    local b1Scan = util.CreateGoldButton(c1, 166, 24, "Скан цен ящиков АХ")
    b1Scan:SetPoint("LEFT", b1Buy, "RIGHT", 8, 0)
    b1Scan:SetScript("OnClick", function()
        if ns.Auction then
            if ns.Auction.Show then ns.Auction.Show("CRATES") end
            if ns.Auction.StartCrateScan then ns.Auction.StartCrateScan() end
        end
    end)

    local chk1 = createStepCheck(c1, b1Scan, 14, "Готово", function(v) Q.SetStepDone(1, v) end)
    y = y + 132

    -- Шаг 2
    local c2 = makeCard(
        child, y, 174,
        "|cffffd100Шаг 2 — Соберите 3 ближайших заказа (рядом с Оргриммаром)|r",
        "Затем сходите и соберите три заказа («Особые доставки» у Докими -> любой из 3 заказов). Вот эти рядом с Оргриммаром — самые близкие и простые (Ясеневый лес, юго-восток). Подойдите к ауку, и мы купим это вместе с вами!"
    )
    local writLines = {}
    for idx = 1, 3 do
        local ln = c2:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
        ln:SetPoint("TOPLEFT", 14, -68 - (idx - 1) * 18)
        ln:SetWidth(670)
        ln:SetJustifyH("LEFT")
        util.SetSingleLine(ln)
        writLines[idx] = ln
    end

    local b2Buy = util.CreateGoldButton(c2, 224, 24, "Купить 3 заказа на АХ (клик-клик)")
    b2Buy:SetPoint("BOTTOMLEFT", 12, 10)
    b2Buy:SetScript("OnClick", function()
        if ns.Auction and ns.Auction.StartQuickWritsBuy then
            ns.Auction.StartQuickWritsBuy(Q.STARTER_WRITS, "Старт: 3 заказа у Оргриммара")
        end
    end)

    local b2Pin = util.CreateGoldButton(c2, 160, 24, "Метка: Ясеневый лес")
    b2Pin:SetPoint("LEFT", b2Buy, "RIGHT", 8, 0)
    b2Pin:SetScript("OnClick", function()
        if ns.MapPin and ns.MapPin.Set then
            ns.MapPin.Set(1440, 0.785, 0.689, "Cowardly Peon (2 заказа рядом)")
        end
    end)

    local chk2 = createStepCheck(c2, b2Pin, 14, "Готово", function(v) Q.SetStepDone(2, v) end)
    y = y + 182

    -- Шаг 3
    local c3 = makeCard(
        child, y, 118,
        "|cff66ff66Шаг 3 — Желаете продолжить прокачку репутации дальше?|r",
        "Если втянулись и хотите качать репутацию дальше — строим полный оптимальный маршрут от Оргриммара (Калимдор -> Восточные королевства, порталы магов, полётки, авто-сдача и массовая закупка комплектов на АХ с конца)."
    )

    local b3Route = util.CreateGoldButton(c3, 240, 26, "Да! Строим маршрут от Оргриммара ->")
    b3Route:SetPoint("BOTTOMLEFT", 12, 10)
    b3Route:SetScript("OnClick", function()
        Q.SetStepDone(3, true)
        Q.SetGuideDone(true)
        if onGoToFullRoute then onGoToFullRoute() end
    end)

    local b3AH = util.CreateGoldButton(c3, 194, 26, "Открыть массовый скуп АХ")
    b3AH:SetPoint("LEFT", b3Route, "RIGHT", 8, 0)
    b3AH:SetScript("OnClick", function()
        Q.SetStepDone(3, true)
        Q.SetGuideDone(true)
        if ns.Auction and ns.Auction.Show then ns.Auction.Show("STAGE") end
        if util and util.RefreshAll then util.RefreshAll() end
    end)

    local chk3 = createStepCheck(c3, b3AH, 12, "Не открывать при входе", function(v) Q.SetGuideDone(v) end)
    y = y + 128

    child:SetHeight(y)

    guideUI = {
        lblStep0 = lblStep0,
        lblStep1 = lblStep1,
        writLines = writLines,
        chk0 = chk0,
        chk1 = chk1,
        chk2 = chk2,
        chk3 = chk3,
    }

    Q.Refresh()
end

function Q.Refresh()
    if not guideUI then return end
    local util = U()

    local fmtCoins = (ns.Auction and ns.Auction.FormatCoins) or function(c) return c and tostring(c) or "?" end

    local cr1, cost1, comp1 = nil, nil, false
    local cr2, cost2, comp2 = nil, nil, false
    if ns.Auction and ns.Auction.GetCheapestCrate then
        cr1, cost1, comp1 = ns.Auction.GetCheapestCrate(1)
        cr2, cost2, comp2 = ns.Auction.GetCheapestCrate(2)
    end

    local packTotal = 0
    if ns.CratePacker and ns.CratePacker.FindFillableCrates then
        packTotal = ns.CratePacker.FindFillableCrates() or 0
    end

    local cr1Name = cr1 and util.GetItemName(cr1.id) or "любой ящик T1"
    local cr1Price = (cost1 and cost1 > 0) and (fmtCoins(cost1) .. (comp1 and "" or " (неполн.)")) or "|cffaaaaaaотсканируйте АХ|r"
    guideUI.lblStep0:SetText(string.format(
        "|cff66ccffСамый дешёвый сейчас:|r %s — %s   |   |cff66ff66Готово к сборке в сумке:|r %d шт.",
        cr1Name, cr1Price, packTotal))

    local cr2Name = cr2 and util.GetItemName(cr2.id) or "любой ящик T1"
    local cr2Price = (cost2 and cost2 > 0) and (fmtCoins(cost2) .. (comp2 and "" or " (неполн.)")) or "|cffaaaaaaнажмите «Скан цен ящиков АХ»|r"
    guideUI.lblStep1:SetText(string.format(
        "|cff66ccff2 самых дешёвых ящика:|r %s x2 — %s",
        cr2Name, cr2Price))

    for i = 1, 3 do
        local qid = Q.STARTER_WRITS[i]
        local w = ns.WRITS and ns.WRITS[qid]
        local ln = guideUI.writLines[i]
        if w and ln then
            local done = util.IsQuestCompleted(w.q)
            local haveW = util.IsQuestInLog(w.q) and 1 or util.GetOwnedOrBoughtCount(w.w)
            local haveI = util.GetOwnedOrBoughtCount(w.item)
            local statusStr
            if done then
                statusStr = "|cff66ff66[Сдан]|r"
            elseif haveW >= 1 and haveI >= (w.qty or 1) then
                statusStr = "|cff33ff99[Готов в сумке]|r"
            else
                statusStr = "|cffffbb33[Нужно купить]|r"
            end
            local est = (ns.Auction and ns.Auction.GetBundleEstimate) and ns.Auction.GetBundleEstimate(w) or nil
            local priceStr = (est and est > 0) and (" — АХ: " .. fmtCoins(est)) or ""
            ln:SetText(string.format("%d) %s  |cffffffff%s|r (%.1f, %.1f)  •  %s (%s)%s",
                i, statusStr, w.nn, w.x * 100, w.y * 100,
                util.GetItemName(w.item), util.GetItemName(w.w):gsub("^[^:]+:%s*", ""), priceStr))
        end
    end

    guideUI.chk0:SetChecked(Q.IsStepDone(0))
    guideUI.chk1:SetChecked(Q.IsStepDone(1))
    guideUI.chk2:SetChecked(Q.IsStepDone(2))
    guideUI.chk3:SetChecked(Q.IsGuideDone())
end

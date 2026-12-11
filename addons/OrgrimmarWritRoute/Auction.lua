-- OrgrimmarWritRoute: Auction.lua (покупка комплектов Заказ+Предмет и Ящик+Содержимое одной кнопкой)
local ADDON, ns = ...
local A = {}
ns.Auction = A

local LIVE_TTL = 45 -- секунд свежести живого скана на АХ
local liveCache = {} -- [itemID] = { isCommodity=bool, unitPrice=copper, qty=num, auctionID=id, itemKey=key, ts=time }
local scanQueue = {}
local scanActive = false
local throttleReady = true
local ahOpen = false
local activeItemQuery = nil -- itemID ожидающий ответа от АХ
local pendingConfirm = nil -- { itemID=id, qty=n, total=copper, ready=bool }
local lastStatusMsg = "Откройте аукцион и нажмите «Купить» или «Сканировать»."

-- Машина автоцепочки покупок одной кнопкой (1 аппаратный клик = 1 транзакция)
local buyQueue = {} -- { { itemID, need, remaining, tag, bundleKey, unitQty, autoReserveTried } }
local buyIdx = 0
local buyTitle = nil
local buyBundleKey = nil
local buyPhase = "IDLE" -- "IDLE" | "SCANNING" | "RESERVING" | "NEED_RESERVE" | "READY" | "WAITING_BUY" | "BLOCKED" | "DONE"
local waitingBuyTs = 0
local lastActionTs = 0
local pendingBid = nil
local hookedAH = false
local lastHookedCommodity = nil
local lastHookedBid = nil

local ahFrame
local ahToggleBtn
local ahFilterMode = "PLAN" -- "PLAN" | "STAGE" | "JACKPOT" | "SAFE" | "CRATES"
local ahSortByProfit = false
local currentEntries = {}
local pendingAutoCheapestCount = nil

local function U() return ns.Util end

local function setSingleLine(fs)
    if fs.SetWordWrap then fs:SetWordWrap(false) end
    if fs.SetMaxLines then fs:SetMaxLines(1) end
end

local function utf8Trunc(s, maxChars)
    if type(s) ~= "string" then return "" end
    local len = #s
    if len == 0 or maxChars <= 0 then return "" end
    local i, count = 1, 0
    while i <= len do
        local b = string.byte(s, i)
        local step = (b < 0x80 and 1) or (b < 0xE0 and 2) or (b < 0xF0 and 3) or 4
        count = count + 1
        if count > maxChars then
            return s:sub(1, i - 1) .. ".."
        end
        i = i + step
    end
    return s
end

local function isAHThrottleReady()
    if C_AuctionHouse and C_AuctionHouse.IsThrottledMessageSystemReady then
        local ok, ready = pcall(C_AuctionHouse.IsThrottledMessageSystemReady)
        if ok then return ready == true end
    end
    return true
end

function A.FormatCoins(copper)
    if not copper or type(copper) ~= "number" or copper <= 0 then
        return "|cff888888?|r"
    end
    local c = math.floor(copper + 0.5)
    local g = math.floor(c / 10000)
    local s = math.floor((c % 10000) / 100)
    if g > 0 then
        return string.format("|cffffd700%dз|r |cffc7c7cf%02dс|r", g, s)
    elseif s > 0 then
        return string.format("|cffc7c7cf%dс|r", s)
    end
    return string.format("|cffeda55f%dм|r", c % 100)
end

-- Оценка цены: сначала живой скан с текущего АХ, затем база Auctionator
function A.GetEstimatedPrice(itemID)
    if not itemID or itemID <= 0 then return nil, nil end
    local lv = liveCache[itemID]
    if lv and lv.unitPrice and lv.unitPrice > 0 then
        local fresh = (time() - (lv.ts or 0)) <= LIVE_TTL
        return lv.unitPrice, (fresh and "LIVE" or "OLD_LIVE")
    end
    if Auctionator and Auctionator.API and Auctionator.API.v1 and Auctionator.API.v1.GetAuctionPriceByItemID then
        local ok, price = pcall(Auctionator.API.v1.GetAuctionPriceByItemID, ADDON, itemID)
        if ok and type(price) == "number" and price > 0 then
            return price, "AUCTIONATOR"
        end
    end
    return nil, nil
end

function A.GetBundleEstimate(w)
    if not w then return nil end
    local util = U()
    local total = 0
    local complete = true
    if not util.IsQuestInLog(w.q) and util.GetOwnedOrBoughtCount(w.w) < 1 then
        local pw = A.GetEstimatedPrice(w.w)
        if pw then total = total + pw else complete = false end
    end
    local needQty = math.max(0, (w.qty or 1) - util.GetOwnedOrBoughtCount(w.item))
    if needQty > 0 then
        local pi = A.GetEstimatedPrice(w.item)
        if pi then total = total + pi * needQty else complete = false end
    end
    return total, complete
end

function A.GetCostPer100Rep(w)
    if not w or not w.rep or w.rep <= 0 then return nil end
    local est, complete = A.GetBundleEstimate(w)
    if not est or est <= 0 or not complete then return nil end
    return (est * 100.0) / w.rep
end

-- Хелперы для Ящиков снабжения и вариантов содержимого
function A.GetCrateBuyQty()
    local n = tonumber(OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.crateBuyQty) or 1
    if n < 1 then n = 1 elseif n > 50 then n = 50 end
    return math.floor(n)
end

function A.SetCrateBuyQty(n)
    local v = tonumber(n) or 1
    if v < 1 then v = 1 elseif v > 50 then v = 50 end
    v = math.floor(v)
    if OrgrimmarWritRouteDB then OrgrimmarWritRouteDB.crateBuyQty = v end
    A.Refresh()
end

function A.GetCrateBundleChoice(cr)
    if not cr or not cr.b or #cr.b == 0 then return nil, 0, nil, nil, 1, 0 end
    local variants = cr.b
    local saved = OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.crateVariantChoice and tonumber(OrgrimmarWritRouteDB.crateVariantChoice[cr.id])
    if saved and saved >= 1 and saved <= #variants and variants[saved] then
        local pair = variants[saved]
        local p = A.GetEstimatedPrice(pair[1])
        return pair[1], pair[2], p, (p and p * pair[2] or nil), saved, #variants
    end

    local bestIdx, bestTotal, bestUnit = 1, nil, nil
    for i = 1, #variants do
        local pair = variants[i]
        local p = A.GetEstimatedPrice(pair[1])
        local tot = p and (p * pair[2]) or nil
        if tot and (not bestTotal or tot < bestTotal) then
            bestTotal = tot
            bestUnit = p
            bestIdx = i
        end
    end
    local chosen = variants[bestIdx]
    return chosen[1], chosen[2], bestUnit or A.GetEstimatedPrice(chosen[1]), bestTotal, bestIdx, #variants
end

function A.CycleCrateVariant(cr)
    if not cr or not cr.b or #cr.b <= 1 then return end
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if type(OrgrimmarWritRouteDB.crateVariantChoice) ~= "table" then OrgrimmarWritRouteDB.crateVariantChoice = {} end
    local _, _, _, _, curIdx, total = A.GetCrateBundleChoice(cr)
    local nextIdx = (curIdx % math.max(1, total)) + 1
    OrgrimmarWritRouteDB.crateVariantChoice[cr.id] = nextIdx
    A.Refresh()
    if ns.CratesCalc and ns.CratesCalc.Refresh then ns.CratesCalc.Refresh() end
end

function A.GetCrateSetEstimate(cr, count)
    count = math.max(1, math.floor(tonumber(count) or 1))
    local util = U()
    local matID, perCrate, _, _, varIdx, varCount = A.GetCrateBundleChoice(cr)
    local haveCrates = util.GetItemCount(cr.id)
    local haveMats = matID and util.GetItemCount(matID) or 0
    local missingCrates = math.max(0, count - haveCrates)
    local missingMats = matID and math.max(0, (count * perCrate) - haveMats) or 0

    local cratePrice = A.GetEstimatedPrice(cr.id)
    local matUnitPrice = matID and A.GetEstimatedPrice(matID) or nil

    local totalCost = 0
    local complete = true
    if missingCrates > 0 then
        if cratePrice then totalCost = totalCost + cratePrice * missingCrates else complete = false end
    end
    if missingMats > 0 then
        if matUnitPrice then totalCost = totalCost + matUnitPrice * missingMats else complete = false end
    end

    return totalCost, complete, cratePrice, matUnitPrice, missingCrates, missingMats, matID, perCrate, varIdx, varCount
end

function A.GetCrateCostPerFavor(cr)
    if not cr or not cr.f or cr.f <= 0 then return nil end
    local tot, complete = A.GetCrateSetEstimate(cr, 1)
    if not tot or tot <= 0 or not complete then return nil end
    return tot / cr.f
end

function A.IsAHOpen()
    if ahOpen then return true end
    local f = _G.AuctionHouseFrame or _G.AuctionFrame
    return (f and f:IsShown()) and true or false
end

function A.OpenInBlizzardAH(itemID)
    local util = U()
    local name = util and util.GetItemName(itemID) or nil
    local ahf = _G.AuctionHouseFrame
    if ahf and ahf:IsShown() and C_AuctionHouse and C_AuctionHouse.MakeItemKey then
        local key = C_AuctionHouse.MakeItemKey(itemID)
        if key and ahf.SelectBrowseResult then
            local ok = pcall(ahf.SelectBrowseResult, ahf, { itemKey = key })
            if ok then return true end
        end
        local bar = ahf.SearchBar
        if bar and bar.SearchBox and name then
            pcall(bar.SearchBox.SetText, bar.SearchBox, name)
            if bar.StartSearch then pcall(bar.StartSearch, bar) end
            return true
        end
    end
    local af = _G.AuctionFrame
    if af and af:IsShown() and _G.BrowseName and name then
        pcall(_G.BrowseName.SetText, _G.BrowseName, name)
        if _G.AuctionFrameBrowse_Search then pcall(_G.AuctionFrameBrowse_Search) end
        return true
    end
    return false
end

local function makeItemSorts()
    if Enum and Enum.AuctionHouseSortOrder then
        local order = Enum.AuctionHouseSortOrder.Price or Enum.AuctionHouseSortOrder.Buyout or 0
        return { { sortOrder = order, reverseSort = false } }
    end
    return {}
end

local function sendQueryForItem(itemID)
    if not A.IsAHOpen() then
        lastStatusMsg = "|cffff6666Сначала откройте окно аукциона у аукционера.|r"
        return false
    end
    if not (C_AuctionHouse and C_AuctionHouse.MakeItemKey and C_AuctionHouse.SendSearchQuery) then
        A.OpenInBlizzardAH(itemID)
        lastStatusMsg = "Открыт поиск в стандартном окне аукциона."
        return false
    end
    if not isAHThrottleReady() then
        return false
    end
    local key = C_AuctionHouse.MakeItemKey(itemID)
    if not key then return false end
    activeItemQuery = itemID
    local ok = pcall(C_AuctionHouse.SendSearchQuery, key, makeItemSorts(), true)
    if not ok then
        activeItemQuery = nil
        return false
    end
    return true
end

local function enqueueScan(itemID)
    if not itemID or itemID <= 0 then return end
    for i = 1, #scanQueue do
        if scanQueue[i] == itemID then return end
    end
    scanQueue[#scanQueue + 1] = itemID
end

local function processNextScan()
    if not A.IsAHOpen() then
        scanActive = false
        wipe(scanQueue)
        return
    end
    if not scanActive or #scanQueue == 0 then
        if scanActive then
            lastStatusMsg = "|cff66ff66Сканирование списка завершено.|r"
        end
        scanActive = false
        if pendingAutoCheapestCount then
            local cnt = pendingAutoCheapestCount
            pendingAutoCheapestCount = nil
            local bestCrate = A.GetCheapestCrate(cnt)
            if bestCrate then
                A.StartCrateBundleBuy(bestCrate, cnt)
                return
            end
        end
        if ahFrame and ahFrame:IsShown() then A.Refresh() end
        return
    end
    if not throttleReady then return end
    local nextId = table.remove(scanQueue, 1)
    if sendQueryForItem(nextId) then
        lastStatusMsg = string.format("Сканирую (%d осталось): %s...", #scanQueue, U().GetItemName(nextId))
    else
        table.insert(scanQueue, 1, nextId)
        lastStatusMsg = "АХ занят — жду ответа для скана..."
    end
    if ahFrame and ahFrame:IsShown() then A.Refresh() end
    if C_Timer and C_Timer.After then
        C_Timer.After(0.45, function()
            if scanActive and #scanQueue > 0 and activeItemQuery == nil then
                processNextScan()
            end
        end)
    end
end

local function hasFreshLive(itemID)
    local lv = liveCache[itemID]
    if not lv or not lv.ts then return false end
    return (time() - lv.ts) <= LIVE_TTL
end

local function getMaxGoldCopper()
    local g = tonumber(OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.maxBundleGold) or 50
    if g <= 0 then g = 50 end
    return g * 10000
end

local function cancelActiveCommodity()
    if pendingConfirm and C_AuctionHouse and C_AuctionHouse.CancelCommoditiesPurchase then
        pcall(C_AuctionHouse.CancelCommoditiesPurchase)
    end
    pendingConfirm = nil
end

function A.StopBuyQueue(msg)
    cancelActiveCommodity()
    pendingBid = nil
    waitingBuyTs = 0
    wipe(buyQueue)
    buyIdx = 0
    buyTitle = nil
    buyBundleKey = nil
    buyPhase = "IDLE"
    if msg then lastStatusMsg = msg end
    A.Refresh()
end

-- Автоподготовка текущего шага очереди (поиск + автопопытка резерва commodity БЕЗ подтверждения покупки)
local function prepareCurrentStep()
    pendingBid = nil
    while buyIdx >= 1 and buyIdx <= #buyQueue and (buyQueue[buyIdx].remaining or 0) <= 0 do
        buyIdx = buyIdx + 1
    end

    if buyIdx < 1 or buyIdx > #buyQueue then
        local title = buyTitle or "комплект"
        cancelActiveCommodity()
        wipe(buyQueue)
        buyIdx = 0
        buyBundleKey = nil
        buyPhase = "DONE"
        lastStatusMsg = "|cff66ff66Покупка завершена:|r " .. title
        A.Refresh()
        return
    end

    if not A.IsAHOpen() then
        buyPhase = "BLOCKED"
        lastStatusMsg = "|cffff6666Откройте окно аукциона!|r"
        A.Refresh()
        return
    end

    local step = buyQueue[buyIdx]
    if not (C_AuctionHouse and C_AuctionHouse.SendSearchQuery) then
        A.OpenInBlizzardAH(step.itemID)
        buyPhase = "BLOCKED"
        lastStatusMsg = "Открыт поиск в стандартном окне АХ."
        A.Refresh()
        return
    end

    if not hasFreshLive(step.itemID) then
        cancelActiveCommodity()
        buyPhase = "SCANNING"
        lastStatusMsg = string.format("Шаг %d/%d (%s): поиск на АХ — %s...",
            buyIdx, #buyQueue, step.tag or "Лот", U().GetItemName(step.itemID))
        if not sendQueryForItem(step.itemID) then
            if C_Timer and C_Timer.After then
                C_Timer.After(0.4, function()
                    if buyPhase == "SCANNING" and activeItemQuery == nil then
                        prepareCurrentStep()
                    end
                end)
            end
        end
        A.Refresh()
        return
    end

    local lv = liveCache[step.itemID]
    if not lv or not lv.unitPrice or lv.unitPrice <= 0 then
        buyPhase = "BLOCKED"
        lastStatusMsg = "|cffff6666Нет лотов на АХ:|r " .. U().GetItemName(step.itemID) .. " (нажмите «Пропуск»)"
        A.Refresh()
        return
    end

    local buyQty = lv.isCommodity and step.remaining or 1
    if lv.isCommodity and (lv.qty or 0) < buyQty then
        buyPhase = "BLOCKED"
        lastStatusMsg = string.format("|cffffbb33На АХ доступно %d из %d:|r %s",
            lv.qty or 0, buyQty, U().GetItemName(step.itemID))
        A.Refresh()
        return
    end

    local stepCost = lv.unitPrice * buyQty
    if stepCost > getMaxGoldCopper() then
        buyPhase = "BLOCKED"
        lastStatusMsg = string.format("|cffff5555СТОП! %s > лимита %dз.|r Увеличьте Лимит (з) или жмите «Пропуск».",
            A.FormatCoins(stepCost), tonumber(OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.maxBundleGold) or 50)
        A.Refresh()
        return
    end

    if lv.isCommodity then
        if pendingConfirm and pendingConfirm.itemID == step.itemID and pendingConfirm.qty == buyQty and pendingConfirm.confirmedPrice == true then
            buyPhase = "READY"
            lastStatusMsg = string.format("|cffffd100Готово (%d/%d):|r %s x%d за %s",
                buyIdx, #buyQueue, U().GetItemName(step.itemID), buyQty, A.FormatCoins(pendingConfirm.total or stepCost))
            A.Refresh()
            return
        end

        if not step.autoReserveTried then
            if not isAHThrottleReady() then
                buyPhase = "RESERVING"
                lastStatusMsg = "Ожидание готовности АХ для резерва цены..."
                if C_Timer and C_Timer.After then
                    C_Timer.After(0.45, function()
                        if buyPhase == "RESERVING" and not (pendingConfirm and pendingConfirm.confirmedPrice) then
                            prepareCurrentStep()
                        end
                    end)
                end
                A.Refresh()
                return
            end

            step.autoReserveTried = true
            cancelActiveCommodity()
            lastActionTs = GetTime()
            local ok, err = pcall(C_AuctionHouse.StartCommoditiesPurchase, step.itemID, buyQty)
            if ok then
                pendingConfirm = { itemID = step.itemID, qty = buyQty, total = stepCost, confirmedPrice = false }
                buyPhase = "RESERVING"
                lastStatusMsg = string.format("Резерв цены (%d/%d): %s x%d...",
                    buyIdx, #buyQueue, U().GetItemName(step.itemID), buyQty)
                if C_Timer and C_Timer.After then
                    local snapID, snapQty = step.itemID, buyQty
                    C_Timer.After(0.85, function()
                        if buyPhase == "RESERVING" and pendingConfirm and pendingConfirm.itemID == snapID and pendingConfirm.qty == snapQty and not pendingConfirm.confirmedPrice then
                            pendingConfirm = nil
                            buyPhase = "NEED_RESERVE"
                            lastStatusMsg = "Нажмите кнопку для резерва цены на АХ."
                            A.Refresh()
                        end
                    end)
                end
            else
                buyPhase = "NEED_RESERVE"
                lastStatusMsg = "Нажмите кнопку для резерва цены (" .. tostring(err) .. ")"
            end
        else
            buyPhase = "NEED_RESERVE"
            lastStatusMsg = string.format("|cffffd100Шаг %d/%d:|r нажмите кнопку для резерва цены (%s x%d).",
                buyIdx, #buyQueue, U().GetItemName(step.itemID), buyQty)
        end
    else
        if not lv.auctionID then
            liveCache[step.itemID] = nil
            prepareCurrentStep()
            return
        end
        buyPhase = "READY"
        lastStatusMsg = string.format("|cffffd100Готово (%d/%d):|r %s за %s — жмите кнопку покупки!",
            buyIdx, #buyQueue, U().GetItemName(step.itemID), A.FormatCoins(lv.unitPrice))
    end
    A.Refresh()
end

-- Единственное место подтверждения покупки: вызывается ТОЛЬКО по клику пользователя
function A.ExecuteOneClick()
    if #buyQueue == 0 or buyIdx < 1 or buyIdx > #buyQueue then
        if ahFilterMode ~= "CRATES" then
            A.StartBulkPlanBuy()
        else
            lastStatusMsg = "Нажмите «Купить xN» на нужном ящике ниже."
            A.Refresh()
        end
        return
    end

    local step = buyQueue[buyIdx]
    if buyPhase == "WAITING_BUY" then
        if (GetTime() - waitingBuyTs) < 1.5 then
            return
        end
        cancelActiveCommodity()
        pendingBid = nil
        liveCache[step.itemID] = nil
        step.autoReserveTried = false
        prepareCurrentStep()
        return
    end

    if buyPhase == "SCANNING" or buyPhase == "RESERVING" then
        prepareCurrentStep()
        return
    end

    if buyPhase == "BLOCKED" then
        liveCache[step.itemID] = nil
        cancelActiveCommodity()
        step.autoReserveTried = false
        prepareCurrentStep()
        return
    end

    if buyPhase == "NEED_RESERVE" then
        if not isAHThrottleReady() then
            lastStatusMsg = "АХ занят долю секунды — нажмите ещё раз."
            A.Refresh()
            return
        end
        local lv = liveCache[step.itemID]
        if not lv or not lv.isCommodity then
            prepareCurrentStep()
            return
        end
        cancelActiveCommodity()
        lastActionTs = GetTime()
        local buyQty = step.remaining
        local ok, err = pcall(C_AuctionHouse.StartCommoditiesPurchase, step.itemID, buyQty)
        if ok then
            pendingConfirm = { itemID = step.itemID, qty = buyQty, total = (lv.unitPrice or 0) * buyQty, confirmedPrice = false }
            buyPhase = "RESERVING"
            lastStatusMsg = string.format("Запрос точной цены (%d/%d): %s x%d...",
                buyIdx, #buyQueue, U().GetItemName(step.itemID), buyQty)
            if C_Timer and C_Timer.After then
                local snapID, snapQty = step.itemID, buyQty
                C_Timer.After(2.0, function()
                    if buyPhase == "RESERVING" and pendingConfirm and pendingConfirm.itemID == snapID and pendingConfirm.qty == snapQty and not pendingConfirm.confirmedPrice then
                        pendingConfirm = nil
                        buyPhase = "NEED_RESERVE"
                        lastStatusMsg = "АХ не ответил — нажмите кнопку для резерва ещё раз."
                        A.Refresh()
                    end
                end)
            end
        else
            buyPhase = "NEED_RESERVE"
            lastStatusMsg = "|cffff6666Ошибка резерва:|r " .. tostring(err)
            print("|cffff5555[Маршрут АХ Резерв]:|r " .. tostring(err))
        end
        A.Refresh()
        return
    end

    if buyPhase == "READY" then
        if not isAHThrottleReady() then
            lastStatusMsg = "АХ занят долю секунды — нажмите ещё раз."
            A.Refresh()
            return
        end
        local lv = liveCache[step.itemID]
        if lv and lv.isCommodity then
            if not (pendingConfirm and pendingConfirm.itemID == step.itemID and pendingConfirm.confirmedPrice == true) then
                buyPhase = "NEED_RESERVE"
                lastStatusMsg = "Сначала зарезервируйте цену на АХ."
                A.Refresh()
                return
            end
            if GetMoney and GetMoney() < (pendingConfirm.total or 0) then
                buyPhase = "BLOCKED"
                lastStatusMsg = "|cffff5555Не хватает золота для покупки!|r"
                A.Refresh()
                return
            end
            lastActionTs = GetTime()
            local ok, err = pcall(C_AuctionHouse.ConfirmCommoditiesPurchase, step.itemID, pendingConfirm.qty)
            if ok then
                buyPhase = "WAITING_BUY"
                waitingBuyTs = GetTime()
                local snapTs = waitingBuyTs
                local snapID = step.itemID
                lastStatusMsg = string.format("|cff66ff66Подтверждена покупка:|r %s x%d...",
                    U().GetItemName(step.itemID), pendingConfirm.qty)
                if C_Timer and C_Timer.After then
                    C_Timer.After(2.5, function()
                        if buyPhase == "WAITING_BUY" and waitingBuyTs == snapTs then
                            cancelActiveCommodity()
                            liveCache[snapID] = nil
                            if buyQueue[buyIdx] then buyQueue[buyIdx].autoReserveTried = false end
                            buyPhase = "BLOCKED"
                            lastStatusMsg = "|cffffaa44АХ не ответил — нажмите кнопку для повтора.|r"
                            A.Refresh()
                        end
                    end)
                end
            else
                cancelActiveCommodity()
                buyPhase = "NEED_RESERVE"
                lastStatusMsg = "|cffff6666Ошибка подтверждения:|r " .. tostring(err)
                print("|cffff5555[Маршрут АХ Подтверждение]:|r " .. tostring(err))
            end
        elseif lv and not lv.isCommodity and lv.auctionID then
            if GetMoney and GetMoney() < (lv.unitPrice or 0) then
                buyPhase = "BLOCKED"
                lastStatusMsg = "|cffff5555Не хватает золота для выкупа!|r"
                A.Refresh()
                return
            end
            lastActionTs = GetTime()
            local ok, err = pcall(C_AuctionHouse.PlaceBid, lv.auctionID, lv.unitPrice)
            if ok then
                pendingBid = {
                    stepIdx = buyIdx,
                    itemID = step.itemID,
                    auctionID = lv.auctionID,
                    qty = math.max(1, lv.qty or 1),
                    price = lv.unitPrice,
                    ts = GetTime(),
                }
                buyPhase = "WAITING_BUY"
                waitingBuyTs = pendingBid.ts
                local snapTs = pendingBid.ts
                lastStatusMsg = string.format("|cff66ff66Отправлен выкуп:|r %s (%s)...",
                    U().GetItemName(step.itemID), A.FormatCoins(lv.unitPrice))
                if C_Timer and C_Timer.After then
                    C_Timer.After(0.55, function()
                        if pendingBid and pendingBid.ts == snapTs then
                            local pb = pendingBid
                            pendingBid = nil
                            local cur = buyQueue[pb.stepIdx]
                            if cur and cur.itemID == pb.itemID then
                                cur.remaining = math.max(0, cur.remaining - pb.qty)
                            end
                            liveCache[pb.itemID] = nil
                            prepareCurrentStep()
                        end
                    end)
                end
            else
                liveCache[step.itemID] = nil
                buyPhase = "BLOCKED"
                lastStatusMsg = "|cffff6666Ошибка выкупа:|r " .. tostring(err)
                print("|cffff5555[Маршрут АХ PlaceBid]:|r " .. tostring(err))
                A.OpenInBlizzardAH(step.itemID)
            end
        else
            liveCache[step.itemID] = nil
            prepareCurrentStep()
        end
    end
    A.Refresh()
end

function A.SkipBuyStep()
    if #buyQueue == 0 or buyIdx < 1 or buyIdx > #buyQueue then return end
    cancelActiveCommodity()
    buyIdx = buyIdx + 1
    prepareCurrentStep()
end

function A.SkipCurrentPerm()
    if ahFilterMode == "CRATES" or #buyQueue == 0 or buyIdx < 1 or buyIdx > #buyQueue then return end
    local step = buyQueue[buyIdx]
    local qid = step.qid or (step.bundleKey and tonumber(tostring(step.bundleKey):match("^W:(%d+)$")))
    if not qid then return end

    U().SetSkipped(qid, true, "Пропущено на АХ")
    cancelActiveCommodity()
    pendingBid = nil
    local killKey = step.bundleKey
    for i = buyIdx, #buyQueue do
        if buyQueue[i].bundleKey == killKey or buyQueue[i].qid == qid then
            buyQueue[i].remaining = 0
        end
    end
    print(string.format("|cffffd100[Скип навсегда]|r %s убран из закупки в «4. Пропущено».",
        U().GetItemName(ns.WRITS[qid] and ns.WRITS[qid].w or step.itemID)))
    prepareCurrentStep()
    U().RefreshAll()
end

function A.StartWritBundleBuy(w)
    if not w then return end
    local util = U()
    local needW = (not util.IsQuestInLog(w.q) and util.GetOwnedOrBoughtCount(w.w) < 1) and 1 or 0
    local needI = math.max(0, (w.qty or 1) - util.GetOwnedOrBoughtCount(w.item))
    if needW == 0 and needI == 0 then
        lastStatusMsg = "|cff66ff66Комплект заказа уже куплен / в сумке / в журнале!|r"
        A.Refresh()
        return
    end

    local key = "W:" .. tostring(w.q)
    if buyBundleKey == key and buyIdx >= 1 and buyIdx <= #buyQueue then
        A.ExecuteOneClick()
        return
    end

    cancelActiveCommodity()
    wipe(buyQueue)
    if needI > 0 then
        buyQueue[#buyQueue + 1] = { itemID = w.item, need = needI, remaining = needI, tag = "Предмет", bundleKey = key, qid = w.q }
    end
    if needW > 0 then
        buyQueue[#buyQueue + 1] = { itemID = w.w, need = needW, remaining = needW, tag = "Свиток", bundleKey = key, qid = w.q }
    end
    buyBundleKey = key
    buyTitle = util.GetItemName(w.w):gsub("^[^:]+:%s*", "")
    buyIdx = 1
    prepareCurrentStep()
    if buyPhase == "READY" and isAHThrottleReady() then
        A.ExecuteOneClick()
    end
end

function A.StartCrateBundleBuy(cr, count)
    if not cr then return end
    count = math.max(1, math.floor(tonumber(count) or A.GetCrateBuyQty()))
    local _, _, _, _, missingCrates, missingMats, matID = A.GetCrateSetEstimate(cr, count)
    if missingCrates == 0 and missingMats == 0 then
        lastStatusMsg = string.format("|cff66ff66Всё для %d ящ. уже в сумке/банке — жмите «Собрать»!|r", count)
        A.Refresh()
        return
    end

    local key = string.format("C:%d:%d:%d", cr.id, count, matID or 0)
    if buyBundleKey == key and buyIdx >= 1 and buyIdx <= #buyQueue then
        A.ExecuteOneClick()
        return
    end

    cancelActiveCommodity()
    wipe(buyQueue)
    if missingCrates > 0 then
        buyQueue[#buyQueue + 1] = { itemID = cr.id, need = missingCrates, remaining = missingCrates, tag = "Ящик", bundleKey = key }
    end
    if missingMats > 0 and matID then
        buyQueue[#buyQueue + 1] = { itemID = matID, need = missingMats, remaining = missingMats, tag = "Содержимое", bundleKey = key }
    end
    buyBundleKey = key
    buyTitle = U().GetItemName(cr.id) .. " x" .. tostring(count)
    buyIdx = 1
    prepareCurrentStep()
    if buyPhase == "READY" and isAHThrottleReady() then
        A.ExecuteOneClick()
    end
end

local function collectEntries()
    local util = U()
    local list = {}
    local hiddenBought = 0
    local onlyMyLevel = OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.onlyMyLevel
    local curStage = ns.GetCurrentStage and ns.GetCurrentStage() or 1

    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        local includeStage = false
        if ahFilterMode == "STAGE" then
            includeStage = (st.id == curStage) or (curStage == 0 and st.id == 1)
        else
            includeStage = not (onlyMyLevel and st.isHigh)
        end

        if includeStage then
            for zi = 1, #(st.zones or {}) do
                local zone = st.zones[zi]
                for pi = 1, #(zone.stops or {}) do
                    local stop = zone.stops[pi]
                    local stopSize = #(stop.q or {})
                    local passJackpot = (ahFilterMode ~= "JACKPOT") or (stopSize >= 3)
                    if passJackpot then
                        for qi = 1, stopSize do
                            local qid = stop.q[qi]
                            local w = ns.WRITS[qid]
                            if w and not util.IsQuestCompleted(qid) and not util.IsSkipped(qid) then
                                local planned = util.IsPlanned(qid)
                                if ahFilterMode ~= "PLAN" or planned then
                                    if util.IsWritPurchasedOrDone(w) then
                                        hiddenBought = hiddenBought + 1
                                    else
                                        list[#list + 1] = {
                                            w = w,
                                            zone = zone,
                                            stop = stop,
                                            planned = planned,
                                            clusterCount = stopSize,
                                        }
                                    end
                                end
                            end
                        end
                    end
                end
            end
        end
    end

    if ahSortByProfit then
        table.sort(list, function(a, b)
            local pa = A.GetCostPer100Rep(a.w)
            local pb = A.GetCostPer100Rep(b.w)
            if (pa == nil) ~= (pb == nil) then return pa ~= nil end
            if pa and pb and pa ~= pb then return pa < pb end
            return a.w.q < b.w.q
        end)
    end

    return list, hiddenBought
end

local function collectCrateEntries()
    local util = U()
    local lvl = util.GetPlayerLevel()
    local onlyMyLevel = OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.onlyMyLevel
    local list = {}
    for i = 1, #(ns.CRATES or {}) do
        local cr = ns.CRATES[i]
        if (not onlyMyLevel) or (cr.l <= math.max(lvl, 35)) then
            list[#list + 1] = cr
        end
    end
    if ahSortByProfit then
        table.sort(list, function(a, b)
            local pa = A.GetCrateCostPerFavor(a)
            local pb = A.GetCrateCostPerFavor(b)
            if (pa == nil) ~= (pb == nil) then return pa ~= nil end
            if pa and pb and pa ~= pb then return pa < pb end
            return a.id < b.id
        end)
    end
    return list
end

function A.StartBulkPlanBuy()
    if ahFilterMode == "CRATES" then
        lastStatusMsg = "В режиме ящиков жмите «Купить xN» на нужном типе ящика."
        A.Refresh()
        return
    end
    local util = U()
    local list = collectEntries()
    cancelActiveCommodity()
    wipe(buyQueue)

    local maxBundles = (ahFilterMode == "SAFE") and 25 or 100
    local selected = {}
    for i = 1, #list do
        if #selected >= maxBundles then break end
        local w = list[i].w
        local needW = (not util.IsQuestInLog(w.q) and util.GetOwnedOrBoughtCount(w.w) < 1) and 1 or 0
        local needI = math.max(0, (w.qty or 1) - util.GetOwnedOrBoughtCount(w.item))
        if needW > 0 or needI > 0 then
            selected[#selected + 1] = { w = w, needW = needW, needI = needI }
        end
    end

    if #selected == 0 then
        lastStatusMsg = "|cff66ff66Все заказы из текущего списка уже куплены или в сумке/банке!|r"
        A.Refresh()
        return
    end

    -- LIFO для почты: покупаем с конца маршрута к началу, чтобы первые точки были наверху почты
    for k = #selected, 1, -1 do
        local s = selected[k]
        local w = s.w
        local key = "W:" .. tostring(w.q)
        if s.needI > 0 then
            buyQueue[#buyQueue + 1] = { itemID = w.item, need = s.needI, remaining = s.needI, tag = "Предмет", bundleKey = key, qid = w.q }
        end
        if s.needW > 0 then
            buyQueue[#buyQueue + 1] = { itemID = w.w, need = s.needW, remaining = s.needW, tag = "Свиток", bundleKey = key, qid = w.q }
        end
    end

    buyBundleKey = "BULK"
    buyTitle = string.format("С конца (%d компл.)", #selected)
    buyIdx = 1
    prepareCurrentStep()
end

function A.StartCrateScan()
    if not A.IsAHOpen() then
        lastStatusMsg = "|cffff6666Сначала подойдите к аукциону!|r"
        A.Refresh()
        return false
    end
    wipe(scanQueue)
    local clist = collectCrateEntries()
    for i = 1, math.min(#clist, 20) do
        local cr = clist[i]
        if not hasFreshLive(cr.id) then enqueueScan(cr.id) end
        local variants = cr.b or {}
        for vi = 1, #variants do
            local matID = variants[vi] and variants[vi][1]
            if matID and not hasFreshLive(matID) then enqueueScan(matID) end
        end
    end
    if #scanQueue == 0 then
        lastStatusMsg = "|cff66ff66Цены ящиков уже в кэше.|r"
        if pendingAutoCheapestCount then
            local cnt = pendingAutoCheapestCount
            pendingAutoCheapestCount = nil
            local bestCrate = A.GetCheapestCrate(cnt)
            if bestCrate then
                A.StartCrateBundleBuy(bestCrate, cnt)
                return true
            end
        end
        A.Refresh()
        return true
    end
    scanActive = true
    processNextScan()
    return true
end

function A.GetCheapestCrate(count)
    count = math.max(1, math.floor(tonumber(count) or 1))
    local bestCompleteCrate, bestCompleteCost = nil, nil
    local bestPartialCrate, bestPartialCost = nil, nil
    for i = 1, #(ns.CRATES or {}) do
        local cr = ns.CRATES[i]
        local tot, complete = A.GetCrateSetEstimate(cr, count)
        if tot and tot > 0 then
            if complete then
                if not bestCompleteCost or tot < bestCompleteCost then
                    bestCompleteCrate = cr
                    bestCompleteCost = tot
                end
            else
                if not bestPartialCost or tot < bestPartialCost then
                    bestPartialCrate = cr
                    bestPartialCost = tot
                end
            end
        end
    end
    if bestCompleteCrate then
        return bestCompleteCrate, bestCompleteCost, true
    elseif bestPartialCrate then
        return bestPartialCrate, bestPartialCost, false
    end
    return ns.CRATES and ns.CRATES[1] or nil, nil, false
end

function A.StartQuickCheapestCrates(count)
    count = math.max(1, math.floor(tonumber(count) or 1))
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    OrgrimmarWritRouteDB.crateBuyQty = count
    ahFilterMode = "CRATES"
    A.Show("CRATES")
    if ahFrame and ahFrame.ebQty then
        ahFrame.ebQty:SetText(tostring(count))
    end
    lastStatusMsg = "|cffffd100Подойдите к аукциону и ПРОСПАМЬТЕ кнопку покупки (клик-клик-клик)!|r"

    local bestCrate, bestCost, bestComplete = A.GetCheapestCrate(count)
    if A.IsAHOpen() then
        if bestCrate and bestCost and bestCost > 0 and bestComplete then
            pendingAutoCheapestCount = nil
            A.StartCrateBundleBuy(bestCrate, count)
            return
        else
            pendingAutoCheapestCount = count
            A.StartCrateScan()
            return
        end
    end
    A.Refresh()
end

function A.StartQuickWritsBuy(qidList, customTitle)
    local util = U()
    if type(qidList) ~= "table" or #qidList == 0 then return end
    local selected = {}
    for i = 1, #qidList do
        local qid = qidList[i]
        local w = ns.WRITS and ns.WRITS[qid]
        if w and not util.IsQuestCompleted(qid) then
            if util.IsSkipped(qid) then util.SetSkipped(qid, false) end
            util.SetPlanned(qid, true)
            local needW = (not util.IsQuestInLog(w.q) and util.GetOwnedOrBoughtCount(w.w) < 1) and 1 or 0
            local needI = math.max(0, (w.qty or 1) - util.GetOwnedOrBoughtCount(w.item))
            if needW > 0 or needI > 0 then
                selected[#selected + 1] = { w = w, needW = needW, needI = needI }
            end
        end
    end

    ahFilterMode = "PLAN"
    A.Show("PLAN")
    cancelActiveCommodity()
    wipe(buyQueue)

    if #selected == 0 then
        buyBundleKey = nil
        buyIdx = 0
        buyPhase = "IDLE"
        lastStatusMsg = "|cff66ff66Все 3 заказа и предметы уже куплены или в сумках!|r"
        util.RefreshAll()
        return
    end

    for k = #selected, 1, -1 do
        local s = selected[k]
        local w = s.w
        local key = "W:" .. tostring(w.q)
        if s.needI > 0 then
            buyQueue[#buyQueue + 1] = { itemID = w.item, need = s.needI, remaining = s.needI, tag = "Предмет", bundleKey = key, qid = w.q }
        end
        if s.needW > 0 then
            buyQueue[#buyQueue + 1] = { itemID = w.w, need = s.needW, remaining = s.needW, tag = "Свиток", bundleKey = key, qid = w.q }
        end
    end

    buyBundleKey = "QUICK_WRITS"
    buyTitle = customTitle or "Старт: 3 заказа"
    buyIdx = 1
    prepareCurrentStep()
    if A.IsAHOpen() then
        lastStatusMsg = "|cffffd100ПРОСПАМЬТЕ кнопку покупки (клик-клик-клик) до завершения 3 заказов!|r"
        if buyPhase == "READY" and isAHThrottleReady() then
            A.ExecuteOneClick()
            return
        end
    else
        lastStatusMsg = "|cffffd100Подойдите к аукциону и ПРОСПАМЬТЕ кнопку покупки (клик-клик-клик)!|r"
    end
    util.RefreshAll()
end

-- Совместимость со старым вызовом
function A.BuyBundleStep(w)
    A.StartWritBundleBuy(w)
end

local function dockToAuctionFrame()
    if not ahFrame then return end
    local f = _G.AuctionHouseFrame or _G.AuctionFrame
    ahFrame:ClearAllPoints()
    if f and f:IsShown() then
        local rightSpace = GetScreenWidth() - (f:GetRight() or 800)
        if rightSpace >= 360 then
            ahFrame:SetPoint("TOPLEFT", f, "TOPRIGHT", 6, 0)
        else
            ahFrame:SetPoint("TOPRIGHT", f, "TOPRIGHT", -6, -40)
        end
    else
        ahFrame:SetPoint("CENTER", 260, 0)
    end
end

local function ensureBlizzardAHToggleButton()
    local parent = _G.AuctionHouseFrame or _G.AuctionFrame
    if not parent or ahToggleBtn then return end
    ahToggleBtn = U().CreateGoldButton(parent, 128, 22, "Маршрут: Заказы")
    ahToggleBtn:SetPoint("TOPRIGHT", parent, "TOPRIGHT", -32, -2)
    ahToggleBtn:SetFrameStrata("HIGH")
    ahToggleBtn:SetScript("OnClick", function()
        A.Toggle()
    end)
end

local function buildAHWindow()
    if ahFrame then return end
    local util = U()

    ahFrame = util.CreateBox("OrgrimmarWritRouteAHFrame", UIParent)
    ahFrame:SetSize(524, 586)
    ahFrame:SetFrameStrata("HIGH")
    ahFrame:EnableMouse(true)
    ahFrame:SetMovable(true)
    ahFrame:SetClampedToScreen(true)
    ahFrame:RegisterForDrag("LeftButton")
    ahFrame:SetScript("OnDragStart", ahFrame.StartMoving)
    ahFrame:SetScript("OnDragStop", ahFrame.StopMovingOrSizing)
    util.ApplyDarkBackdrop(ahFrame, 0.08, 0.07, 0.06, 0.96, 0.78, 0.62, 0.28)
    tinsert(UISpecialFrames, "OrgrimmarWritRouteAHFrame")

    local close = CreateFrame("Button", nil, ahFrame, "UIPanelCloseButton")
    close:SetPoint("TOPRIGHT", -4, -4)

    ahFrame.title = ahFrame:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
    ahFrame.title:SetPoint("TOPLEFT", 12, -10)
    ahFrame.title:SetText("|cffffd100Аукцион — Покупка комплектов (1 клик)|r")

    ahFrame.sub = ahFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    ahFrame.sub:SetPoint("TOPLEFT", 12, -31)
    ahFrame.sub:SetWidth(500)
    ahFrame.sub:SetJustifyH("LEFT")
    setSingleLine(ahFrame.sub)

    -- Row 1: Filter pills + Route button
    ahFrame.filterBtns = {}
    local fSpecs = {
        { id="PLAN",    w=76, txt="План (*)" },
        { id="STAGE",   w=56, txt="Этап" },
        { id="JACKPOT", w=78, txt="Джекпоты" },
        { id="SAFE",    w=64, txt="Все 45" },
        { id="CRATES",  w=68, txt="Ящики" },
    }
    local fx = 12
    for i = 1, #fSpecs do
        local sp = fSpecs[i]
        local b = util.CreateGoldButton(ahFrame, sp.w, 22, sp.txt)
        b:SetPoint("TOPLEFT", fx, -50)
        b:SetScript("OnClick", function()
            ahFilterMode = sp.id
            A.StopBuyQueue()
        end)
        ahFrame.filterBtns[sp.id] = b
        fx = fx + sp.w + 4
    end

    local btnResetMail = util.CreateGoldButton(ahFrame, 56, 22, "Почта")
    btnResetMail:SetPoint("TOPRIGHT", -80, -50)
    btnResetMail:SetScript("OnClick", function()
        util.ClearPendingMail()
        lastStatusMsg = "|cff66ccffСчётчик покупок в почте сброшен.|r"
        util.RefreshAll()
    end)
    btnResetMail:SetScript("OnEnter", function(self)
        local tot = 0
        for _, v in pairs(util.GetCharBought()) do tot = tot + (tonumber(v) or 0) end
        GameTooltip:SetOwner(self, "ANCHOR_TOP")
        GameTooltip:AddLine("Учёт покупок в почте", 1, 0.82, 0)
        GameTooltip:AddLine(string.format("Сейчас зафиксировано (ожидает в почте): %d шт.", tot), 1, 1, 1)
        GameTooltip:AddLine("ЛКМ: сбросить счётчик почты (если отменили покупку или удалили письма).", 0.7, 0.85, 1, true)
        GameTooltip:Show()
    end)
    btnResetMail:SetScript("OnLeave", function() GameTooltip:Hide() end)

    local btnRoute = util.CreateGoldButton(ahFrame, 64, 22, "Маршрут")
    btnRoute:SetPoint("TOPRIGHT", -12, -50)
    btnRoute:SetScript("OnClick", function()
        if OrgrimmarWritRoute_Toggle then OrgrimmarWritRoute_Toggle() end
    end)

    -- Row 2: Scan + Gold limit + Bulk/CrateQty + Sort
    local btnScan = util.CreateGoldButton(ahFrame, 112, 22, "Сканировать")
    btnScan:SetPoint("TOPLEFT", 12, -76)
    btnScan:SetScript("OnClick", function()
        if not A.IsAHOpen() then
            lastStatusMsg = "|cffff6666Сначала подойдите к аукциону!|r"
            A.Refresh()
            return
        end
        wipe(scanQueue)
        if ahFilterMode == "CRATES" then
            local clist = collectCrateEntries()
            for i = 1, math.min(#clist, 20) do
                local cr = clist[i]
                if not hasFreshLive(cr.id) then enqueueScan(cr.id) end
                local matID = A.GetCrateBundleChoice(cr)
                if matID and not hasFreshLive(matID) then enqueueScan(matID) end
            end
        else
            local list = collectEntries()
            local toScan = {}
            for i = 1, #list do
                if #toScan >= 25 then break end
                local w = list[i].w
                local needW = (not util.IsQuestInLog(w.q) and util.GetOwnedOrBoughtCount(w.w) < 1)
                local needI = (util.GetOwnedOrBoughtCount(w.item) < (w.qty or 1))
                if needW or needI then
                    toScan[#toScan + 1] = w
                end
            end
            for i = #toScan, 1, -1 do
                local w = toScan[i]
                if util.GetOwnedOrBoughtCount(w.item) < (w.qty or 1) and not hasFreshLive(w.item) then enqueueScan(w.item) end
                if (not util.IsQuestInLog(w.q)) and util.GetOwnedOrBoughtCount(w.w) < 1 and not hasFreshLive(w.w) then enqueueScan(w.w) end
            end
        end
        if #scanQueue == 0 then
            lastStatusMsg = "Все нужные предметы уже в сумке или свежие в кэше."
            A.Refresh()
        else
            scanActive = true
            processNextScan()
        end
    end)

    local lblLim = ahFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    lblLim:SetPoint("TOPLEFT", 130, -81)
    lblLim:SetText("Лимит(з):")

    local ebLim = CreateFrame("EditBox", nil, ahFrame, "InputBoxTemplate")
    ebLim:SetSize(40, 20)
    ebLim:SetPoint("TOPLEFT", 194, -77)
    ebLim:SetAutoFocus(false)
    ebLim:SetNumeric(true)
    ebLim:SetMaxLetters(4)
    ebLim:SetText(tostring(tonumber(OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.maxBundleGold) or 50))
    ebLim:SetScript("OnTextChanged", function(self)
        local v = tonumber(self:GetText())
        if v and v > 0 and OrgrimmarWritRouteDB then
            OrgrimmarWritRouteDB.maxBundleGold = v
        end
    end)
    ebLim:SetScript("OnEscapePressed", function(self) self:ClearFocus() end)
    ahFrame.ebLim = ebLim

    local btnBuyPlan = util.CreateGoldButton(ahFrame, 134, 22, "Скупить с конца")
    btnBuyPlan:SetPoint("TOPLEFT", 242, -76)
    btnBuyPlan:SetScript("OnClick", function()
        A.StartBulkPlanBuy()
    end)
    btnBuyPlan:SetScript("OnEnter", function(self)
        GameTooltip:SetOwner(self, "ANCHOR_TOP")
        GameTooltip:AddLine("Массовая скупка (LIFO для почты)", 1, 0.82, 0)
        GameTooltip:AddLine("Покупает от конца маршрута к началу: первые точки маршрута будут наверху почты и точно влезут в сумки!", 1, 1, 1, true)
        GameTooltip:Show()
    end)
    btnBuyPlan:SetScript("OnLeave", function() GameTooltip:Hide() end)
    ahFrame.btnBuyPlan = btnBuyPlan

    -- Crate Quantity controls (only shown in CRATES mode)
    local lblQty = ahFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    lblQty:SetPoint("TOPLEFT", 242, -81)
    lblQty:SetText("Ящ:")
    ahFrame.lblQty = lblQty

    local btnQtyMinus = util.CreateGoldButton(ahFrame, 22, 22, "-")
    btnQtyMinus:SetPoint("TOPLEFT", 268, -76)
    ahFrame.btnQtyMinus = btnQtyMinus

    local ebCrateQty = CreateFrame("EditBox", nil, ahFrame, "InputBoxTemplate")
    ebCrateQty:SetSize(34, 20)
    ebCrateQty:SetPoint("TOPLEFT", 296, -77)
    ebCrateQty:SetAutoFocus(false)
    ebCrateQty:SetNumeric(true)
    ebCrateQty:SetMaxLetters(2)
    ebCrateQty:SetText(tostring(A.GetCrateBuyQty()))
    ebCrateQty:SetScript("OnTextChanged", function(self, userInput)
        if not userInput then return end
        local v = tonumber(self:GetText())
        if v and v >= 1 then
            if v > 50 then v = 50 end
            if OrgrimmarWritRouteDB then OrgrimmarWritRouteDB.crateBuyQty = v end
            A.Refresh()
        end
    end)
    ebCrateQty:SetScript("OnEscapePressed", function(self) self:ClearFocus() end)
    ahFrame.ebCrateQty = ebCrateQty

    local btnQtyPlus = util.CreateGoldButton(ahFrame, 22, 22, "+")
    btnQtyPlus:SetPoint("TOPLEFT", 334, -76)
    ahFrame.btnQtyPlus = btnQtyPlus

    btnQtyMinus:SetScript("OnClick", function()
        A.SetCrateBuyQty(A.GetCrateBuyQty() - 1)
    end)
    btnQtyPlus:SetScript("OnClick", function()
        A.SetCrateBuyQty(A.GetCrateBuyQty() + 1)
    end)

    local btnSort = util.CreateGoldButton(ahFrame, 126, 22, "По маршруту")
    btnSort:SetPoint("TOPRIGHT", -12, -76)
    btnSort:SetScript("OnClick", function()
        ahSortByProfit = not ahSortByProfit
        A.Refresh()
    end)
    ahFrame.btnSort = btnSort

    -- Row 3: Quick-Buy One-Button Master Bar
    local quickBox = util.CreateBox(nil, ahFrame)
    quickBox:SetPoint("TOPLEFT", 12, -104)
    quickBox:SetSize(500, 52)
    util.ApplyDarkBackdrop(quickBox, 0.11, 0.09, 0.06, 0.94, 0.85, 0.68, 0.25)

    ahFrame.qStatus = quickBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    ahFrame.qStatus:SetPoint("TOPLEFT", 8, -7)
    ahFrame.qStatus:SetWidth(484)
    ahFrame.qStatus:SetJustifyH("LEFT")
    setSingleLine(ahFrame.qStatus)

    ahFrame.btnOneClick = util.CreateGoldButton(quickBox, 286, 22, "Скупить с конца (1 кнопкой)")
    ahFrame.btnOneClick:SetPoint("BOTTOMLEFT", 8, 6)
    ahFrame.btnOneClick:SetScript("OnClick", function()
        A.ExecuteOneClick()
    end)

    ahFrame.btnSkip = util.CreateGoldButton(quickBox, 62, 22, "Далее")
    ahFrame.btnSkip:SetPoint("BOTTOMLEFT", 298, 6)
    ahFrame.btnSkip:SetScript("OnClick", function()
        A.SkipBuyStep()
    end)

    ahFrame.btnSkipPerm = util.CreateGoldButton(quickBox, 74, 22, "Скип навс.")
    ahFrame.btnSkipPerm:SetPoint("BOTTOMLEFT", 364, 6)
    ahFrame.btnSkipPerm:SetScript("OnClick", function()
        A.SkipCurrentPerm()
    end)

    ahFrame.btnStop = util.CreateGoldButton(quickBox, 50, 22, "Стоп")
    ahFrame.btnStop:SetPoint("BOTTOMRIGHT", -8, 6)
    ahFrame.btnStop:SetScript("OnClick", function()
        A.StopBuyQueue("Покупка остановлена.")
    end)

    -- Scroll list
    local box = util.CreateBox(nil, ahFrame)
    box:SetPoint("TOPLEFT", 12, -162)
    box:SetSize(500, 380)
    util.ApplyDarkBackdrop(box, 0.05, 0.04, 0.04, 0.9, 0.45, 0.36, 0.2)

    local sf = CreateFrame("ScrollFrame", "OrgrimmarWritRouteAHScroll", box, "UIPanelScrollFrameTemplate")
    sf:SetPoint("TOPLEFT", 6, -6)
    sf:SetPoint("BOTTOMRIGHT", -26, 6)

    local child = CreateFrame("Frame", nil, sf)
    child:SetSize(468, 10)
    sf:SetScrollChild(child)
    ahFrame.child = child
    ahFrame.rows = {}

    -- Footer: status left + CratePacker button right
    ahFrame.status = ahFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    ahFrame.status:SetPoint("BOTTOMLEFT", 12, 13)
    ahFrame.status:SetPoint("BOTTOMRIGHT", -186, 13)
    ahFrame.status:SetJustifyH("LEFT")
    setSingleLine(ahFrame.status)

    if ns.CratePacker and ns.CratePacker.CreatePackButton then
        ahFrame.btnPackCrate = ns.CratePacker.CreatePackButton(ahFrame, 168, 22, true)
        ahFrame.btnPackCrate:SetPoint("BOTTOMRIGHT", -12, 8)
    end
end

local function refreshQuickBuyBar()
    if not ahFrame then return end
    local qLen = #buyQueue
    local hasActive = (qLen > 0 and buyIdx >= 1 and buyIdx <= qLen)

    if ahFrame.btnSkip then ahFrame.btnSkip:SetEnabled(hasActive) end
    if ahFrame.btnStop then ahFrame.btnStop:SetEnabled(hasActive) end
    if ahFrame.btnSkipPerm then
        local canPerm = hasActive and ahFilterMode ~= "CRATES" and (buyQueue[buyIdx].qid ~= nil or (buyQueue[buyIdx].bundleKey and tostring(buyQueue[buyIdx].bundleKey):match("^W:")))
        ahFrame.btnSkipPerm:SetEnabled(canPerm and true or false)
    end

    if not hasActive then
        ahFrame.qStatus:SetText("|cffffd100Очередь 1-клик:|r выберите «Купить компл.» или «Скупить с конца» (старт — сверху почты).")
        if ahFilterMode == "CRATES" then
            ahFrame.btnOneClick:SetText("Выберите ящик ниже (Купить xN)")
            ahFrame.btnOneClick:SetEnabled(false)
        else
            ahFrame.btnOneClick:SetText("Скупить с конца (1 кнопкой)")
            ahFrame.btnOneClick:SetEnabled(true)
        end
        return
    end

    ahFrame.btnOneClick:SetEnabled(true)
    local step = buyQueue[buyIdx]
    local itemName = U().GetItemName(step.itemID):gsub("^[^:]+:%s*", "")
    local lv = liveCache[step.itemID]
    local qtyStr = (lv and not lv.isCommodity) and string.format("1/%d", step.remaining) or ("x" .. tostring(step.remaining))
    local cost = (pendingConfirm and pendingConfirm.itemID == step.itemID and pendingConfirm.total)
        or (lv and lv.unitPrice and (lv.unitPrice * (lv.isCommodity and step.remaining or 1)))
        or nil

    ahFrame.qStatus:SetText(string.format("|cffffd100[%s]|r Шаг %d/%d (%s): %s %s  •  %s",
        buyTitle or "Комплект", buyIdx, qLen, step.tag or "Лот", itemName, qtyStr, A.FormatCoins(cost)))

    local shortLabel = utf8Trunc(itemName, 18)
    if buyPhase == "READY" then
        ahFrame.btnOneClick:SetText(string.format("|cff66ff66>> КУПИТЬ (%d/%d): %s %s <<|r",
            buyIdx, qLen, shortLabel, qtyStr))
    elseif buyPhase == "NEED_RESERVE" then
        ahFrame.btnOneClick:SetText(string.format("|cffffd100>> РЕЗЕРВ ЦЕНЫ (%d/%d): %s %s <<|r",
            buyIdx, qLen, shortLabel, qtyStr))
    elseif buyPhase == "SCANNING" then
        ahFrame.btnOneClick:SetText(string.format("Ищу на АХ (%d/%d)...", buyIdx, qLen))
    elseif buyPhase == "RESERVING" then
        ahFrame.btnOneClick:SetText(string.format("Резерв цены (%d/%d)...", buyIdx, qLen))
    elseif buyPhase == "WAITING_BUY" then
        ahFrame.btnOneClick:SetText("Покупка...")
    elseif buyPhase == "BLOCKED" then
        ahFrame.btnOneClick:SetText("|cffffaa44Повторить шаг / Перескан|r")
    else
        ahFrame.btnOneClick:SetText("Продолжить покупку")
    end
end

local function getOrCreateRow(i)
    local util = U()
    local row = ahFrame.rows[i]
    if row then return row end

    row = CreateFrame("Frame", nil, ahFrame.child)
    row:SetSize(466, 68)
    row.bg = row:CreateTexture(nil, "BACKGROUND")
    row.bg:SetAllPoints()

    row.l1 = row:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
    row.l1:SetPoint("TOPLEFT", 6, -6)
    row.l1:SetWidth(298)
    row.l1:SetJustifyH("LEFT")
    setSingleLine(row.l1)

    row.l2 = row:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    row.l2:SetPoint("TOPLEFT", 6, -26)
    row.l2:SetWidth(298)
    row.l2:SetJustifyH("LEFT")
    setSingleLine(row.l2)

    row.l3 = row:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    row.l3:SetPoint("TOPLEFT", 6, -45)
    row.l3:SetWidth(298)
    row.l3:SetJustifyH("LEFT")
    setSingleLine(row.l3)

    row.btnSkip = util.CreateGoldButton(row, 40, 18, "Скип")
    row.btnSkip:SetPoint("TOPRIGHT", -118, -4)

    row.btnStar = util.CreateGoldButton(row, 28, 18, "*")
    row.btnStar:SetPoint("TOPRIGHT", -86, -4)

    row.btnFindW = util.CreateGoldButton(row, 36, 18, "Св.")
    row.btnFindW:SetPoint("TOPRIGHT", -46, -4)

    row.btnFindI = util.CreateGoldButton(row, 38, 18, "Тов.")
    row.btnFindI:SetPoint("TOPRIGHT", -4, -4)

    row.btnBuy = util.CreateGoldButton(row, 122, 22, "Купить компл.")
    row.btnBuy:SetPoint("TOPRIGHT", -4, -27)

    ahFrame.rows[i] = row
    return row
end

function A.Refresh()
    if not ahFrame or not ahFrame:IsShown() then return end
    local util = U()

    for id, b in pairs(ahFrame.filterBtns) do
        if id == ahFilterMode then b:LockHighlight() else b:UnlockHighlight() end
    end

    local isCrates = (ahFilterMode == "CRATES")
    if ahFrame.btnBuyPlan then ahFrame.btnBuyPlan:SetShown(not isCrates) end
    if ahFrame.lblQty then ahFrame.lblQty:SetShown(isCrates) end
    if ahFrame.btnQtyMinus then ahFrame.btnQtyMinus:SetShown(isCrates) end
    if ahFrame.ebCrateQty then
        ahFrame.ebCrateQty:SetShown(isCrates)
        if not ahFrame.ebCrateQty:HasFocus() then
            ahFrame.ebCrateQty:SetText(tostring(A.GetCrateBuyQty()))
        end
    end
    if ahFrame.btnQtyPlus then ahFrame.btnQtyPlus:SetShown(isCrates) end

    if ahFrame.btnSort then
        if isCrates then
            ahFrame.btnSort:SetText(ahSortByProfit and "Цена / 1 ТО" or "По тиру/ур.")
        else
            ahFrame.btnSort:SetText(ahSortByProfit and "Выгода/100" or "По маршруту")
        end
    end

    refreshQuickBuyBar()
    if ns.CratePacker and ns.CratePacker.RefreshButtons then
        ns.CratePacker.RefreshButtons()
    end

    local ahStateStr = A.IsAHOpen() and "|cff66ff66Аукцион открыт|r" or "|cffffaa44Аукцион закрыт (оценка из базы)|r"
    ahFrame.status:SetText(lastStatusMsg)

    for i = 1, #ahFrame.rows do ahFrame.rows[i]:Hide() end

    local y = 0
    if isCrates then
        local crateList = collectCrateEntries()
        local qtyCount = A.GetCrateBuyQty()
        local totalCratesEst = 0
        for i = 1, #crateList do
            local est = A.GetCrateSetEstimate(crateList[i], qtyCount)
            if est and est > 0 then totalCratesEst = totalCratesEst + est end
        end
        ahFrame.sub:SetText(string.format("%s  •  Ящиков: %d  •  Кол-во: x%d  •  Суммарно: %s",
            ahStateStr, #crateList, qtyCount, A.FormatCoins(totalCratesEst)))

        for i = 1, #crateList do
            local cr = crateList[i]
            local row = getOrCreateRow(i)
            row:ClearAllPoints()
            row:SetPoint("TOPLEFT", 0, -y)

            local totEst, _, crateP, matUnitP, missC, missM, matID, perCrate, varIdx, varCount = A.GetCrateSetEstimate(cr, qtyCount)
            local haveC = util.GetItemCount(cr.id)
            local needM = qtyCount * perCrate
            local haveM = matID and util.GetItemCount(matID) or 0
            local readyAll = (missC == 0 and missM == 0)

            row.bg:SetColorTexture(readyAll and 0.08 or 0.13, readyAll and 0.16 or 0.11, 0.09, 0.88)

            local qCol = (cr.q == 2) and "|cff33ff33" or "|cffffffff"
            local favTotal = (cr.f or 0) * qtyCount
            local pFavor = (totEst and totEst > 0 and cr.f > 0) and (" • " .. A.FormatCoins(totEst / favTotal) .. "/ТО") or ""
            row.l1:SetText(string.format("%s[T%d +%d ТО]|r x%d (%s%s)",
                qCol, cr.t, favTotal, qtyCount, A.FormatCoins(totEst), pFavor))

            local cStat = (missC == 0) and string.format("|cff66ff66[%d/%d]|r", haveC, qtyCount)
                or string.format("|cffffbb33[%d/%d]|r %s", haveC, qtyCount, crateP and A.FormatCoins(crateP * missC) or "|cff888888[?]|r")
            row.l2:SetText(string.format("Ящик: %s  %s", util.GetItemName(cr.id), cStat))

            local matName = matID and util.GetItemName(matID) or "?"
            local mStat = (missM == 0) and string.format("|cff66ff66[%d/%d]|r", haveM, needM)
                or string.format("|cffffbb33[%d/%d]|r %s", haveM, needM, matUnitP and A.FormatCoins(matUnitP * missM) or "|cff888888[?]|r")
            row.l3:SetText(string.format("Содерж.: %s x%d (%dx%d)  %s", matName, needM, qtyCount, perCrate, mStat))

            row.btnSkip:Hide()
            row.btnStar:SetText(string.format("%d/%d", varIdx or 1, math.max(1, varCount or 1)))
            row.btnStar:SetScript("OnClick", function()
                A.CycleCrateVariant(cr)
            end)

            row.btnFindW:SetText("Ящ.")
            row.btnFindI:SetText("Тов.")
            row.btnFindW:SetScript("OnClick", function() A.OpenInBlizzardAH(cr.id) end)
            row.btnFindI:SetScript("OnClick", function() if matID then A.OpenInBlizzardAH(matID) end end)

            local thisKey = string.format("C:%d:%d:%d", cr.id, qtyCount, matID or 0)
            local isThisActive = (buyBundleKey == thisKey and buyIdx >= 1 and buyIdx <= #buyQueue)

            if readyAll then
                row.btnBuy:SetText("|cff66ff66Готово|r")
                row.btnBuy:SetEnabled(false)
            else
                row.btnBuy:SetEnabled(true)
                if isThisActive and buyPhase == "READY" then
                    row.btnBuy:SetText("|cff66ff66>> КУПИТЬ <<|r")
                elseif isThisActive and buyPhase == "NEED_RESERVE" then
                    row.btnBuy:SetText("|cffffd100>> РЕЗЕРВ <<|r")
                elseif isThisActive and buyPhase == "BLOCKED" then
                    row.btnBuy:SetText("|cffffaa44Повторить|r")
                elseif isThisActive and (buyPhase == "SCANNING" or buyPhase == "RESERVING") then
                    row.btnBuy:SetText("Ждите АХ...")
                else
                    row.btnBuy:SetText("Купить x" .. tostring(qtyCount))
                end
                row.btnBuy:SetScript("OnClick", function()
                    A.StartCrateBundleBuy(cr, qtyCount)
                end)
            end

            row:Show()
            y = y + 72
        end
        ahFrame.child:SetHeight(math.max(10, y))
        return
    end

    -- режим заказов (PLAN / STAGE / JACKPOT / SAFE)
    local entries, hiddenBought = collectEntries()
    currentEntries = entries
    local totalEst = 0
    for i = 1, #currentEntries do
        local est = A.GetBundleEstimate(currentEntries[i].w)
        if est and est > 0 then totalEst = totalEst + est end
    end
    ahFrame.sub:SetText(string.format("%s  •  Купить: %d  •  Куплено/готово: %d  •  Оценка: %s",
        ahStateStr, #currentEntries, hiddenBought or 0, A.FormatCoins(totalEst)))

    for i = 1, #currentEntries do
        local e = currentEntries[i]
        local w = e.w
        local row = getOrCreateRow(i)
        row:ClearAllPoints()
        row:SetPoint("TOPLEFT", 0, -y)

        local ownW = util.GetItemCount(w.w)
        local mailW = util.GetPendingMailCount(w.w)
        local totW = util.IsQuestInLog(w.q) and 1 or (ownW + mailW)
        local needI = w.qty or 1
        local ownI = util.GetItemCount(w.item)
        local mailI = util.GetPendingMailCount(w.item)
        local totI = ownI + mailI
        local readyAll = (totW >= 1) and (totI >= needI)

        row.bg:SetColorTexture(readyAll and 0.08 or 0.13, readyAll and 0.16 or 0.11, 0.09, 0.88)

        local pw = A.GetEstimatedPrice(w.w)
        local pi = A.GetEstimatedPrice(w.item)
        local bundleEst = A.GetBundleEstimate(w)
        local c100 = A.GetCostPer100Rep(w)
        local c100Str = c100 and string.format(" • %s/100р", A.FormatCoins(c100)) or ""
        row.l1:SetText(string.format("|cffffd100[R%d +%d]|r %s • %s (%s%s)",
            w.r, w.rep, e.zone.name, e.stop.nn, A.FormatCoins(bundleEst), c100Str))

        local wStat = (ownW >= 1) and "|cff66ff66[Есть]|r"
            or ((totW >= 1) and "|cff66ccff[Куплено/почта]|r" or (pw and A.FormatCoins(pw) or "|cff888888[?]|r"))
        local shortWrit = util.GetItemName(w.w):gsub("^[^:]+:%s*", "")
        row.l2:SetText(string.format("Свиток: %s  %s", shortWrit, wStat))

        local iStat
        if ownI >= needI then
            iStat = string.format("|cff66ff66[%d/%d]|r", ownI, needI)
        elseif totI >= needI then
            iStat = string.format("|cff66ccff[%d+%dп/%d]|r", ownI, mailI, needI)
        else
            iStat = string.format("|cffffbb33[%d/%d]|r %s", totI, needI, pi and A.FormatCoins(pi * (needI - totI)) or "|cff888888[?]|r")
        end
        row.l3:SetText(string.format("Наполн.: %s x%d  %s", util.GetItemName(w.item), needI, iStat))

        row.btnSkip:Show()
        row.btnSkip:SetScript("OnClick", function()
            util.SetSkipped(w.q, true, "Пропущено на АХ")
            util.RefreshAll()
        end)

        row.btnStar:SetText(e.planned and "|cffffd100*|r" or "|cff888888+|r")
        row.btnStar:SetScript("OnClick", function()
            util.TogglePlanned(w.q)
            util.RefreshAll()
        end)

        row.btnFindW:SetText("Св.")
        row.btnFindI:SetText("Тов.")
        row.btnFindW:SetScript("OnClick", function() A.OpenInBlizzardAH(w.w) end)
        row.btnFindI:SetScript("OnClick", function() A.OpenInBlizzardAH(w.item) end)

        local thisKey = "W:" .. tostring(w.q)
        local isThisActive = (buyBundleKey == thisKey and buyIdx >= 1 and buyIdx <= #buyQueue)

        if readyAll then
            row.btnBuy:SetText("|cff66ff66Готово|r")
            row.btnBuy:SetEnabled(false)
        else
            row.btnBuy:SetEnabled(true)
            if isThisActive and buyPhase == "READY" then
                row.btnBuy:SetText("|cff66ff66>> КУПИТЬ <<|r")
            elseif isThisActive and buyPhase == "NEED_RESERVE" then
                row.btnBuy:SetText("|cffffd100>> РЕЗЕРВ <<|r")
            elseif isThisActive and buyPhase == "BLOCKED" then
                row.btnBuy:SetText("|cffffaa44Повторить|r")
            elseif isThisActive and (buyPhase == "SCANNING" or buyPhase == "RESERVING") then
                row.btnBuy:SetText("Ждите АХ...")
            else
                row.btnBuy:SetText("Купить компл.")
            end
            row.btnBuy:SetScript("OnClick", function()
                A.StartWritBundleBuy(w)
            end)
        end

        row:Show()
        y = y + 72
    end
    ahFrame.child:SetHeight(math.max(10, y))
end

function A.Show(modeOverride)
    buildAHWindow()
    if modeOverride then ahFilterMode = modeOverride end
    dockToAuctionFrame()
    ahFrame:Show()
    A.Refresh()
end

function A.Toggle()
    buildAHWindow()
    if ahFrame:IsShown() then
        ahFrame:Hide()
    else
        A.Show()
    end
end

local function installAHHooks()
    if hookedAH or not C_AuctionHouse or not hooksecurefunc then return end
    hookedAH = true

    if C_AuctionHouse.ConfirmCommoditiesPurchase then
        pcall(hooksecurefunc, C_AuctionHouse, "ConfirmCommoditiesPurchase", function(itemID, quantity)
            local id = tonumber(itemID)
            if id and id > 0 then
                lastHookedCommodity = { itemID = id, qty = tonumber(quantity) or 1, ts = GetTime() }
            end
        end)
    end

    if C_AuctionHouse.PlaceBid then
        pcall(hooksecurefunc, C_AuctionHouse, "PlaceBid", function(auctionID)
            if not auctionID then return end
            local itemID, qty = nil, 1
            if pendingBid and pendingBid.auctionID == auctionID then
                itemID = pendingBid.itemID
                qty = pendingBid.qty or 1
            elseif C_AuctionHouse.GetAuctionInfoByID then
                local okI, inf = pcall(C_AuctionHouse.GetAuctionInfoByID, auctionID)
                if okI and type(inf) == "table" and inf.itemKey and inf.itemKey.itemID then
                    itemID = inf.itemKey.itemID
                    qty = inf.quantity or 1
                end
            end
            if not itemID then
                for id, lv in pairs(liveCache) do
                    if type(lv) == "table" and lv.auctionID == auctionID then
                        itemID = id
                        qty = lv.qty or 1
                        break
                    end
                end
            end
            if itemID then
                lastHookedBid = { itemID = itemID, qty = qty, ts = GetTime() }
                local snapTs = lastHookedBid.ts
                if C_Timer and C_Timer.After then
                    C_Timer.After(0.55, function()
                        if lastHookedBid and lastHookedBid.ts == snapTs then
                            local lb = lastHookedBid
                            lastHookedBid = nil
                            U().AddPendingMailBuy(lb.itemID, lb.qty)
                            U().RefreshAll()
                        end
                    end)
                end
            end
        end)
    end
end

function A.Init()
    installAHHooks()
    local ev = CreateFrame("Frame")
    for _, e in ipairs({
        "AUCTION_HOUSE_SHOW",
        "AUCTION_HOUSE_CLOSED",
        "COMMODITY_SEARCH_RESULTS_UPDATED",
        "ITEM_SEARCH_RESULTS_UPDATED",
        "COMMODITY_PRICE_UPDATED",
        "COMMODITY_PRICE_UNAVAILABLE",
        "COMMODITY_PURCHASE_SUCCEEDED",
        "COMMODITY_PURCHASE_FAILED",
        "AUCTION_HOUSE_THROTTLED_SYSTEM_READY",
        "AUCTION_HOUSE_THROTTLED_MESSAGE_DROPPED",
        "AUCTION_HOUSE_SHOW_ERROR",
        "AUCTION_HOUSE_SHOW_NOTIFICATION",
        "UI_ERROR_MESSAGE",
        "BAG_UPDATE_DELAYED",
    }) do
        pcall(ev.RegisterEvent, ev, e)
    end

    ev:SetScript("OnEvent", function(_, event, a1, a2)
        if event == "AUCTION_HOUSE_SHOW" then
            ahOpen = true
            installAHHooks()
            ensureBlizzardAHToggleButton()
            A.Show("PLAN")
            return
        elseif event == "AUCTION_HOUSE_CLOSED" then
            ahOpen = false
            scanActive = false
            activeItemQuery = nil
            wipe(scanQueue)
            A.StopBuyQueue("Аукцион закрыт.")
            return
        elseif event == "COMMODITY_SEARCH_RESULTS_UPDATED" then
            local itemID = tonumber(a1) or activeItemQuery
            activeItemQuery = nil
            if itemID and C_AuctionHouse and C_AuctionHouse.GetCommoditySearchResultInfo then
                local okCnt, n = pcall(C_AuctionHouse.GetNumCommoditySearchResults, itemID)
                local count = (okCnt and type(n) == "number") and n or 0
                if count > 0 then
                    local okInfo, info = pcall(C_AuctionHouse.GetCommoditySearchResultInfo, itemID, 1)
                    if okInfo and type(info) == "table" and info.unitPrice then
                        local avail = 0
                        if C_AuctionHouse.GetCommoditySearchResultsQuantity then
                            local okQ, totalQ = pcall(C_AuctionHouse.GetCommoditySearchResultsQuantity, itemID)
                            if okQ and type(totalQ) == "number" and totalQ > 0 then
                                avail = totalQ
                            end
                        end
                        if avail == 0 then
                            for k = 1, math.min(count, 10) do
                                local okK, infK = pcall(C_AuctionHouse.GetCommoditySearchResultInfo, itemID, k)
                                if okK and type(infK) == "table" and infK.quantity then avail = avail + infK.quantity end
                            end
                        end
                        liveCache[itemID] = { isCommodity = true, unitPrice = info.unitPrice, qty = avail, ts = time() }
                    end
                else
                    liveCache[itemID] = { isCommodity = true, unitPrice = 0, qty = 0, ts = time() }
                end
            end
            if scanActive then
                processNextScan()
            elseif buyPhase == "SCANNING" then
                prepareCurrentStep()
            elseif ahFrame and ahFrame:IsShown() then
                A.Refresh()
            end
            return
        elseif event == "ITEM_SEARCH_RESULTS_UPDATED" then
            local itemKey = a1
            local itemID = (type(itemKey) == "table" and itemKey.itemID) or activeItemQuery
            activeItemQuery = nil
            if itemID and itemKey and C_AuctionHouse and C_AuctionHouse.GetItemSearchResultInfo then
                local okCnt, n = pcall(C_AuctionHouse.GetNumItemSearchResults, itemKey)
                local count = (okCnt and type(n) == "number") and n or 0
                if count > 0 then
                    local bestPrice, bestInfo = nil, nil
                    for k = 1, math.min(count, 25) do
                        local okI, inf = pcall(C_AuctionHouse.GetItemSearchResultInfo, itemKey, k)
                        if okI and type(inf) == "table" and not inf.containsOwnerItem and not inf.containsAccountItem then
                            if type(inf.buyoutAmount) == "number" and inf.buyoutAmount > 0 and inf.auctionID then
                                if not bestPrice or inf.buyoutAmount < bestPrice then
                                    bestPrice = inf.buyoutAmount
                                    bestInfo = inf
                                end
                            end
                        end
                    end
                    if bestInfo then
                        liveCache[itemID] = {
                            isCommodity = false,
                            unitPrice = bestPrice,
                            qty = bestInfo.quantity or 1,
                            auctionID = bestInfo.auctionID,
                            itemKey = itemKey,
                            ts = time()
                        }
                    else
                        liveCache[itemID] = { isCommodity = false, unitPrice = 0, qty = 0, ts = time() }
                    end
                else
                    liveCache[itemID] = { isCommodity = false, unitPrice = 0, qty = 0, ts = time() }
                end
            end
            if scanActive then
                processNextScan()
            elseif buyPhase == "SCANNING" then
                prepareCurrentStep()
            elseif ahFrame and ahFrame:IsShown() then
                A.Refresh()
            end
            return
        elseif event == "COMMODITY_PRICE_UPDATED" then
            if pendingConfirm and pendingConfirm.itemID then
                if type(a2) == "number" and a2 > 0 then
                    pendingConfirm.total = a2
                elseif type(a1) == "number" and a1 > 0 then
                    pendingConfirm.total = a1 * (pendingConfirm.qty or 1)
                end
                pendingConfirm.confirmedPrice = true
                if buyPhase == "RESERVING" or buyPhase == "NEED_RESERVE" or buyPhase == "READY" then
                    buyPhase = "READY"
                    lastStatusMsg = string.format("|cffffd100Готово (%d/%d):|r %s x%d за %s",
                        math.max(1, buyIdx), math.max(1, #buyQueue),
                        U().GetItemName(pendingConfirm.itemID), pendingConfirm.qty or 1, A.FormatCoins(pendingConfirm.total))
                end
                if ahFrame and ahFrame:IsShown() then A.Refresh() end
            end
            return
        elseif event == "COMMODITY_PRICE_UNAVAILABLE" then
            local failedID = pendingConfirm and pendingConfirm.itemID
            pendingConfirm = nil
            if failedID then liveCache[failedID] = nil end
            if #buyQueue > 0 then
                buyPhase = "BLOCKED"
                lastStatusMsg = "|cffff6666Товар раскупили по этой цене — нажмите кнопку для перескана.|r"
            end
            if ahFrame and ahFrame:IsShown() then A.Refresh() end
            return
        elseif event == "COMMODITY_PURCHASE_SUCCEEDED" then
            local boughtID = (lastHookedCommodity and (GetTime() - lastHookedCommodity.ts) <= 5.0 and lastHookedCommodity.itemID)
                or (pendingConfirm and pendingConfirm.itemID)
            local boughtQty = (lastHookedCommodity and (GetTime() - lastHookedCommodity.ts) <= 5.0 and lastHookedCommodity.qty)
                or (pendingConfirm and pendingConfirm.qty) or 1
            lastHookedCommodity = nil
            pendingConfirm = nil
            waitingBuyTs = 0
            if boughtID then
                liveCache[boughtID] = nil
                U().AddPendingMailBuy(boughtID, boughtQty)
            end
            if #buyQueue > 0 and buyIdx >= 1 and buyIdx <= #buyQueue then
                buyQueue[buyIdx].remaining = 0
                buyIdx = buyIdx + 1
                prepareCurrentStep()
            else
                lastStatusMsg = "|cff66ff66Покупка завершена!|r"
            end
            U().RefreshAll()
            return
        elseif event == "COMMODITY_PURCHASE_FAILED" then
            lastHookedCommodity = nil
            local failedID = pendingConfirm and pendingConfirm.itemID
            pendingConfirm = nil
            waitingBuyTs = 0
            if failedID then liveCache[failedID] = nil end
            if #buyQueue > 0 then
                buyPhase = "BLOCKED"
                lastStatusMsg = "|cffff6666Покупка не удалась — нажмите кнопку для перескана.|r"
            else
                lastStatusMsg = "|cffff6666Покупка не удалась — обновите цену сканом.|r"
            end
            if ahFrame and ahFrame:IsShown() then A.Refresh() end
            return
        elseif event == "AUCTION_HOUSE_THROTTLED_MESSAGE_DROPPED" then
            lastHookedBid = nil
            lastHookedCommodity = nil
            if #buyQueue > 0 then
                if buyPhase == "RESERVING" then
                    pendingConfirm = nil
                    buyPhase = "NEED_RESERVE"
                    lastStatusMsg = "АХ был занят — нажмите кнопку для резерва цены."
                    if ahFrame and ahFrame:IsShown() then A.Refresh() end
                elseif buyPhase == "WAITING_BUY" then
                    waitingBuyTs = 0
                    if pendingBid then
                        pendingBid = nil
                        buyPhase = "READY"
                    else
                        pendingConfirm = nil
                        buyPhase = "NEED_RESERVE"
                    end
                    lastStatusMsg = "|cffffaa44Запрос отклонён АХ (слишком быстро) — нажмите ещё раз.|r"
                    if ahFrame and ahFrame:IsShown() then A.Refresh() end
                end
            end
            return
        elseif event == "AUCTION_HOUSE_SHOW_ERROR" or event == "UI_ERROR_MESSAGE" then
            lastHookedBid = nil
            lastHookedCommodity = nil
            if A.IsAHOpen() and (GetTime() - lastActionTs) <= 2.0 and #buyQueue > 0 and (buyPhase == "WAITING_BUY" or buyPhase == "RESERVING") then
                local step = buyQueue[buyIdx]
                cancelActiveCommodity()
                pendingBid = nil
                waitingBuyTs = 0
                if step then
                    liveCache[step.itemID] = nil
                    step.autoReserveTried = false
                end
                buyPhase = "BLOCKED"
                local msgTxt = (event == "UI_ERROR_MESSAGE" and type(a2) == "string" and a2 ~= "") and a2 or "Ошибка АХ (лот уже куплен или не хватает золота)"
                lastStatusMsg = "|cffff6666" .. msgTxt .. "|r"
                print("|cffff5555[Маршрут АХ]:|r " .. msgTxt)
                if ahFrame and ahFrame:IsShown() then A.Refresh() end
            end
            return
        elseif event == "AUCTION_HOUSE_THROTTLED_SYSTEM_READY" then
            throttleReady = true
            if scanActive then
                processNextScan()
            elseif buyPhase == "SCANNING" and activeItemQuery == nil then
                prepareCurrentStep()
            elseif buyPhase == "RESERVING" and pendingConfirm == nil then
                prepareCurrentStep()
            end
            return
        elseif event == "BAG_UPDATE_DELAYED" then
            if ahFrame and ahFrame:IsShown() then A.Refresh() end
        end
    end)
end

-- OrgrimmarWritRoute: Core.lua (маршрут от Оргриммара v1.2.0: порталы, полётки, нить на карте, выгода, ящики, АХ)
local ADDON, ns = ...

local FACTION_ID = 2587 -- Suministros y Logistica de Durotar (Орда)
local STANDING_CAPS = { [1]=36000, [2]=3000, [3]=3000, [4]=3000, [5]=6000, [6]=12000, [7]=21000, [8]=999 }

local U = {}
ns.Util = U

local function safeCall(fn, ...)
    if type(fn) ~= "function" then return nil end
    local ok, a, b, c, d, e, f = pcall(fn, ...)
    if ok then return a, b, c, d, e, f end
    return nil
end

local function isSecret(v)
    return issecretvalue and issecretvalue(v) or false
end

local function plainVal(v)
    if isSecret(v) then return nil end
    return v
end

function U.GetPlayerLevel()
    local lvl = plainVal(safeCall(UnitLevel, "player"))
    return tonumber(lvl) or 45
end

local requestedItems = {}
function U.GetItemName(itemID)
    if not itemID or itemID <= 0 then return "?" end
    local name
    if C_Item and C_Item.GetItemNameByID then
        name = plainVal(safeCall(C_Item.GetItemNameByID, itemID))
    end
    if not name and GetItemInfo then
        name = plainVal(safeCall(GetItemInfo, itemID))
    end
    if not name and not requestedItems[itemID] then
        requestedItems[itemID] = true
        if C_Item and C_Item.RequestLoadItemDataByID then
            pcall(C_Item.RequestLoadItemDataByID, itemID)
        elseif GetItemInfo then
            pcall(GetItemInfo, itemID)
        end
    end
    return name or ("Предмет #" .. tostring(itemID))
end

function U.GetItemCount(itemID)
    if not itemID or itemID <= 0 then return 0 end
    local cnt
    if C_Item and C_Item.GetItemCount then
        cnt = plainVal(safeCall(C_Item.GetItemCount, itemID, true))
    elseif GetItemCount then
        cnt = plainVal(safeCall(GetItemCount, itemID, true))
    end
    return tonumber(cnt) or 0
end

function U.GetBagItemCount(itemID)
    if not itemID or itemID <= 0 then return 0 end
    local cnt
    if C_Item and C_Item.GetItemCount then
        cnt = plainVal(safeCall(C_Item.GetItemCount, itemID, false))
    elseif GetItemCount then
        cnt = plainVal(safeCall(GetItemCount, itemID, false))
    end
    return tonumber(cnt) or 0
end

function U.IsQuestCompleted(questID)
    if not questID or questID <= 0 then return false end
    local done
    if C_QuestLog and C_QuestLog.IsQuestFlaggedCompleted then
        done = plainVal(safeCall(C_QuestLog.IsQuestFlaggedCompleted, questID))
    elseif IsQuestFlaggedCompleted then
        done = plainVal(safeCall(IsQuestFlaggedCompleted, questID))
    end
    return done == true
end

function U.IsQuestInLog(questID)
    if not questID or questID <= 0 then return false end
    local idx
    if C_QuestLog and C_QuestLog.GetLogIndexForQuestID then
        idx = plainVal(safeCall(C_QuestLog.GetLogIndexForQuestID, questID))
    elseif GetQuestLogIndexByID then
        idx = plainVal(safeCall(GetQuestLogIndexByID, questID))
    end
    return type(idx) == "number" and idx > 0
end

function U.GetFactionStanding()
    local d = safeCall(C_Reputation and C_Reputation.GetFactionDataByID, FACTION_ID)
    if type(d) == "table" and not isSecret(d.name) and d.name then
        local st = tonumber(plainVal(d.reaction)) or 4
        local cur = tonumber(plainVal(d.currentStanding)) or 0
        local lo = tonumber(plainVal(d.currentReactionThreshold)) or 0
        local hi = tonumber(plainVal(d.nextReactionThreshold)) or lo
        return tostring(d.name), st, math.max(0, cur - lo), math.max(0, hi - lo)
    end
    if GetFactionInfoByID then
        local name, _, st, lo, hi, val = safeCall(GetFactionInfoByID, FACTION_ID)
        name = plainVal(name)
        if type(name) == "string" and name ~= "" then
            st = tonumber(plainVal(st)) or 4
            lo = tonumber(plainVal(lo)) or 0
            hi = tonumber(plainVal(hi)) or lo
            val = tonumber(plainVal(val)) or lo
            return name, st, math.max(0, val - lo), math.max(0, hi - lo)
        end
    end
    return "Дуротарское снабжение", nil, 0, 0
end

function U.StandingLabel(st)
    if not st then return "Не открыта" end
    local g = _G["FACTION_STANDING_LABEL" .. tostring(st)]
    if type(g) == "string" and g ~= "" then return g end
    return "Ур. " .. tostring(st)
end

local function forecastStanding(curSt, curInTier, curMax, addRep)
    local st = curSt or 4
    local cur = curInTier or 0
    local mx = (curMax and curMax > 0) and curMax or (STANDING_CAPS[st] or 3000)
    local rem = math.max(0, addRep or 0)
    while rem > 0 and st < 8 do
        local left = math.max(0, mx - cur)
        if rem < left then
            cur = cur + rem
            rem = 0
        else
            rem = rem - left
            st = st + 1
            cur = 0
            mx = STANDING_CAPS[st] or 1000
        end
    end
    if st >= 8 then
        cur = math.min(999, cur + rem)
        mx = 999
    end
    return st, cur, mx
end

function U.ApplyDarkBackdrop(frame, bgR, bgG, bgB, bgA, brR, brG, brB)
    if frame.SetBackdrop then
        local ok = pcall(frame.SetBackdrop, frame, {
            bgFile = "Interface\\Buttons\\WHITE8X8",
            edgeFile = "Interface\\Tooltips\\UI-Tooltip-Border",
            tile = true, tileSize = 16, edgeSize = 12,
            insets = { left = 3, right = 3, top = 3, bottom = 3 }
        })
        if ok then
            pcall(frame.SetBackdropColor, frame, bgR, bgG, bgB, bgA)
            pcall(frame.SetBackdropBorderColor, frame, brR, brG, brB, 0.9)
            return
        end
    end
    local bg = frame:CreateTexture(nil, "BACKGROUND")
    bg:SetAllPoints()
    bg:SetColorTexture(bgR, bgG, bgB, bgA)
end

function U.CreateBox(name, parent)
    local tpl = BackdropTemplateMixin and "BackdropTemplate" or nil
    return CreateFrame("Frame", name, parent, tpl)
end

function U.CreateGoldButton(parent, width, height, text)
    local b = CreateFrame("Button", nil, parent, "UIPanelButtonTemplate")
    b:SetSize(width, height)
    b:SetText(text)
    return b
end

function U.SetSingleLine(fs)
    if fs.SetWordWrap then fs:SetWordWrap(false) end
    if fs.SetMaxLines then fs:SetMaxLines(1) end
end

local function getCharKey()
    local n = plainVal(safeCall(UnitName, "player")) or "Player"
    local r = plainVal(safeCall(GetRealmName)) or "Realm"
    return tostring(n) .. "-" .. tostring(r)
end

function U.GetCharPlan()
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if type(OrgrimmarWritRouteDB.charPlans) ~= "table" then OrgrimmarWritRouteDB.charPlans = {} end
    local key = getCharKey()
    if type(OrgrimmarWritRouteDB.charPlans[key]) ~= "table" then
        OrgrimmarWritRouteDB.charPlans[key] = {}
    end
    return OrgrimmarWritRouteDB.charPlans[key]
end

function U.IsPlanned(qid) return U.GetCharPlan()[qid] == true end
function U.SetPlanned(qid, val)
    local p = U.GetCharPlan()
    if val then p[qid] = true else p[qid] = nil end
end
function U.TogglePlanned(qid)
    local nextVal = not U.IsPlanned(qid)
    U.SetPlanned(qid, nextVal)
    return nextVal
end

-- Пропущенные навсегда заказы (per-character)
function U.GetCharSkipped()
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if type(OrgrimmarWritRouteDB.charSkipped) ~= "table" then OrgrimmarWritRouteDB.charSkipped = {} end
    local key = getCharKey()
    if type(OrgrimmarWritRouteDB.charSkipped[key]) ~= "table" then
        OrgrimmarWritRouteDB.charSkipped[key] = {}
    end
    return OrgrimmarWritRouteDB.charSkipped[key]
end

function U.IsSkipped(qid)
    return U.GetCharSkipped()[qid] ~= nil
end

function U.SetSkipped(qid, val, reason)
    if not qid then return end
    local s = U.GetCharSkipped()
    if val then
        s[qid] = { ts = time(), reason = reason or "Пропущено" }
        U.SetPlanned(qid, false)
    else
        s[qid] = nil
    end
end

function U.SkipStop(stop, reason)
    if not stop or not stop.q then return 0 end
    local cnt = 0
    for i = 1, #stop.q do
        local qid = stop.q[i]
        if not U.IsQuestCompleted(qid) and not U.IsSkipped(qid) then
            U.SetSkipped(qid, true, reason or ("Точка: " .. tostring(stop.nn or "?")))
            cnt = cnt + 1
        end
    end
    return cnt
end

function U.SkipZone(zone, reason)
    if not zone or not zone.stops then return 0 end
    local cnt = 0
    for i = 1, #zone.stops do
        cnt = cnt + U.SkipStop(zone.stops[i], reason or ("Локация: " .. tostring(zone.name or "?")))
    end
    return cnt
end

function U.RestoreZoneSkipped(zone)
    if not zone or not zone.stops then return 0 end
    local cnt = 0
    for i = 1, #zone.stops do
        local stp = zone.stops[i]
        for qi = 1, #(stp.q or {}) do
            local qid = stp.q[qi]
            if U.IsSkipped(qid) then
                U.SetSkipped(qid, false)
                cnt = cnt + 1
            end
        end
    end
    return cnt
end

function U.CountSkipped()
    local cnt = 0
    for _ in pairs(U.GetCharSkipped()) do cnt = cnt + 1 end
    return cnt
end

function U.ClearAllSkipped()
    wipe(U.GetCharSkipped())
end

-- Учёт купленных на аукционе предметов, ожидающих в почте (per-character)
local prevBagCounts = {}

function U.GetCharBought()
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if type(OrgrimmarWritRouteDB.charBought) ~= "table" then OrgrimmarWritRouteDB.charBought = {} end
    local key = getCharKey()
    if type(OrgrimmarWritRouteDB.charBought[key]) ~= "table" then
        OrgrimmarWritRouteDB.charBought[key] = {}
    end
    return OrgrimmarWritRouteDB.charBought[key]
end

function U.GetPendingMailCount(itemID)
    if not itemID or itemID <= 0 then return 0 end
    return tonumber(U.GetCharBought()[itemID]) or 0
end

function U.AddPendingMailBuy(itemID, qty)
    if not itemID or itemID <= 0 then return end
    local add = math.max(1, math.floor(tonumber(qty) or 1))
    local b = U.GetCharBought()
    b[itemID] = (tonumber(b[itemID]) or 0) + add
    prevBagCounts[itemID] = U.GetBagItemCount(itemID)
end

function U.ClearPendingMail()
    wipe(U.GetCharBought())
    wipe(prevBagCounts)
end

function U.ReconcilePendingMailWithBags()
    local b = U.GetCharBought()
    for itemID, pending in pairs(b) do
        local cur = U.GetBagItemCount(itemID)
        local prev = prevBagCounts[itemID]
        if prev ~= nil and cur > prev then
            local delta = cur - prev
            local left = (tonumber(pending) or 0) - delta
            if left <= 0 then
                b[itemID] = nil
            else
                b[itemID] = left
            end
        end
        prevBagCounts[itemID] = cur
    end
end

function U.GetOwnedOrBoughtCount(itemID)
    return U.GetItemCount(itemID) + U.GetPendingMailCount(itemID)
end

function U.IsWritPurchasedOrDone(w)
    if not w then return false end
    if U.IsQuestCompleted(w.q) then return true end
    local hasW = U.IsQuestInLog(w.q) or (U.GetOwnedOrBoughtCount(w.w) >= 1)
    local hasI = U.GetOwnedOrBoughtCount(w.item) >= (w.qty or 1)
    return hasW and hasI
end

-- Taxi flight nodes memory
local function getKnownTaxiMap()
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if type(OrgrimmarWritRouteDB.knownTaxi) ~= "table" then OrgrimmarWritRouteDB.knownTaxi = {} end
    local key = getCharKey()
    if type(OrgrimmarWritRouteDB.knownTaxi[key]) ~= "table" then
        OrgrimmarWritRouteDB.knownTaxi[key] = {}
    end
    return OrgrimmarWritRouteDB.knownTaxi[key]
end

local function recordOpenedTaxiNodes()
    if not NumTaxiNodes or not TaxiNodeName then return end
    local okN, n = pcall(NumTaxiNodes)
    if not okN or type(n) ~= "number" or n <= 0 then return end
    local tbl = getKnownTaxiMap()
    for i = 1, n do
        local name = plainVal(safeCall(TaxiNodeName, i))
        if type(name) == "string" and name ~= "" then
            tbl[name:lower()] = true
        end
    end
    U.RefreshAll()
end

function U.IsTaxiKnown(keys)
    local tbl = getKnownTaxiMap()
    if not next(tbl) then return nil end -- Ещё не открывали мастера полётов
    for _, k in ipairs(keys or {}) do
        local low = k:lower()
        for nodeName, _ in pairs(tbl) do
            if nodeName:find(low, 1, true) then return true end
        end
    end
    return false
end

-- State
local mainFrame
local shopFrame
local state = {
    mode = "ROUTE",      -- "ROUTE" | "PLANNER" | "CRATES"
    stageId = 1,
    plannerFilter = "PLAN", -- "PLAN" | "READY" | "TODO" | "DONE"
    plannerSortProfit = false,
    selectedStopKey = nil,
    onlyMyLevel = true,
    hideCompleted = true,
    jackpotsOnly = false,
    preferPortals = true,
    showMapThread = true,
    autoTurnIn = true,
}

function ns.GetCurrentStage() return state.stageId end

local function saveNavState()
    if type(OrgrimmarWritRouteDB) ~= "table" then return end
    OrgrimmarWritRouteDB.lastStageId = state.stageId
    OrgrimmarWritRouteDB.lastStopKey = state.selectedStopKey
end

local refreshUI

function U.RefreshAll()
    if refreshUI and mainFrame and mainFrame:IsShown() then refreshUI() end
    if ns.Auction and ns.Auction.Refresh then ns.Auction.Refresh() end
    if ns.CratesCalc and ns.CratesCalc.Refresh then ns.CratesCalc.Refresh() end
    if ns.Hud and ns.Hud.Refresh then ns.Hud.Refresh() end
    if ns.CratePacker and ns.CratePacker.RefreshButtons then ns.CratePacker.RefreshButtons() end
    if ns.QuickGuide and ns.QuickGuide.Refresh then ns.QuickGuide.Refresh() end
end

local function initDB()
    if type(OrgrimmarWritRouteDB) ~= "table" then OrgrimmarWritRouteDB = {} end
    if OrgrimmarWritRouteDB.minimapAngle == nil then OrgrimmarWritRouteDB.minimapAngle = 215 end
    if OrgrimmarWritRouteDB.maxBundleGold == nil then OrgrimmarWritRouteDB.maxBundleGold = 50 end
    if OrgrimmarWritRouteDB.onlyMyLevel == nil then OrgrimmarWritRouteDB.onlyMyLevel = (U.GetPlayerLevel() < 50) end
    if OrgrimmarWritRouteDB.hideCompleted == nil then OrgrimmarWritRouteDB.hideCompleted = true end
    if OrgrimmarWritRouteDB.preferPortals == nil then OrgrimmarWritRouteDB.preferPortals = true end
    if OrgrimmarWritRouteDB.showMapThread == nil then OrgrimmarWritRouteDB.showMapThread = true end
    if OrgrimmarWritRouteDB.autoTurnIn == nil then OrgrimmarWritRouteDB.autoTurnIn = true end
    if OrgrimmarWritRouteDB.showHud == nil then OrgrimmarWritRouteDB.showHud = true end
    if OrgrimmarWritRouteDB.crateBuyQty == nil then OrgrimmarWritRouteDB.crateBuyQty = 1 end
    if type(OrgrimmarWritRouteDB.crateVariantChoice) ~= "table" then OrgrimmarWritRouteDB.crateVariantChoice = {} end

    state.onlyMyLevel = OrgrimmarWritRouteDB.onlyMyLevel
    state.hideCompleted = OrgrimmarWritRouteDB.hideCompleted
    state.preferPortals = OrgrimmarWritRouteDB.preferPortals
    state.showMapThread = OrgrimmarWritRouteDB.showMapThread
    state.autoTurnIn = OrgrimmarWritRouteDB.autoTurnIn

    if OrgrimmarWritRouteDB.lastStageId ~= nil then
        local stId = tonumber(OrgrimmarWritRouteDB.lastStageId)
        if stId and stId >= 0 and stId <= 5 then
            if state.onlyMyLevel and stId == 5 then stId = 1 end
            state.stageId = stId
        end
    end
    if type(OrgrimmarWritRouteDB.lastStopKey) == "string" then
        state.selectedStopKey = OrgrimmarWritRouteDB.lastStopKey
    end

    local doneWrits = 0
    for qid, _ in pairs(ns.WRITS or {}) do
        if U.IsQuestCompleted(qid) then
            doneWrits = doneWrits + 1
            if doneWrits >= 3 then break end
        end
    end
    if not (ns.QuickGuide and ns.QuickGuide.IsGuideDone and ns.QuickGuide.IsGuideDone()) and doneWrits < 3 then
        state.mode = "GUIDE"
    end
end

local function getStopMetrics(stop)
    local activeTotal = 0
    local rem, repRem, ready = 0, 0, 0
    for i = 1, #(stop.q or {}) do
        local qid = stop.q[i]
        local w = ns.WRITS[qid]
        if w and not U.IsSkipped(qid) then
            activeTotal = activeTotal + 1
            if not U.IsQuestCompleted(qid) then
                rem = rem + 1
                repRem = repRem + (w.rep or 0)
                if U.GetItemCount(w.w) >= 1 and U.GetItemCount(w.item) >= (w.qty or 1) then
                    ready = ready + 1
                end
            end
        end
    end
    return activeTotal, rem, repRem, ready
end

local function getVisibleStagesEntries(stageId)
    local rows = {}
    if stageId == 0 then
        for idx = 1, #(ns.INTRO_QUESTS or {}) do
            local intro = ns.INTRO_QUESTS[idx]
            rows[#rows + 1] = {
                kind = "intro",
                key = "intro_" .. tostring(idx),
                intro = intro,
                nn = intro.npc,
                m = intro.map,
                x = intro.x,
                y = intro.y,
            }
        end
        return rows
    end

    local st
    for i = 1, #(ns.ROUTE_STAGES or {}) do
        if ns.ROUTE_STAGES[i].id == stageId then st = ns.ROUTE_STAGES[i] break end
    end
    if not st then return rows end

    for zi = 1, #(st.zones or {}) do
        local zone = st.zones[zi]
        local zStops = {}
        local zRem, zRep = 0, 0
        for si = 1, #(zone.stops or {}) do
            local stop = zone.stops[si]
            local total, rem, repRem, ready = getStopMetrics(stop)
            local passJackpot = (not state.jackpotsOnly) or (total >= 3)
            local passDone = (not state.hideCompleted) or (rem > 0)
            if total > 0 and passJackpot and passDone then
                zRem = zRem + rem
                zRep = zRep + repRem
                zStops[#zStops + 1] = {
                    kind = "stop",
                    key = string.format("%d_%d_%d", stageId, zi, si),
                    stageId = stageId,
                    zi = zi,
                    si = si,
                    zone = zone,
                    stop = stop,
                    total = total,
                    rem = rem,
                    repRem = repRem,
                    ready = ready,
                }
            end
        end
        if #zStops > 0 then
            rows[#rows + 1] = {
                kind = "zone",
                key = "z_" .. tostring(stageId) .. "_" .. tostring(zi),
                zone = zone,
                rem = zRem,
                repRem = zRep,
            }
            for k = 1, #zStops do rows[#rows + 1] = zStops[k] end
        end
    end
    return rows
end

local function updateWorldMapThreadFromStage(stageId, selectedKey)
    if not (ns.MapPin and ns.MapPin.SetRouteOverlay) then return end
    if stageId == 0 then
        local introStops = {}
        for i = 1, #(ns.INTRO_QUESTS or {}) do
            local it = ns.INTRO_QUESTS[i]
            introStops[#introStops + 1] = { m = it.map, x = it.x, y = it.y, nn = it.npc, rem = 1, key = "intro_" .. tostring(i) }
        end
        ns.MapPin.SetRouteOverlay(introStops, 1, state.showMapThread)
        if ns.Hud and ns.Hud.Refresh then ns.Hud.Refresh() end
        return
    end
    local rows = getVisibleStagesEntries(stageId)
    local stops = {}
    local activeIdx = 0
    for i = 1, #rows do
        local r = rows[i]
        if r.kind == "stop" and r.stop and r.stop.m and r.stop.m > 0 then
            stops[#stops + 1] = {
                m = r.stop.m,
                x = r.stop.x,
                y = r.stop.y,
                nn = r.stop.nn,
                rem = r.rem,
                key = r.key,
            }
            if r.key == selectedKey then
                activeIdx = #stops
            end
        end
    end
    if activeIdx == 0 and #stops > 0 then activeIdx = 1 end
    ns.MapPin.SetRouteOverlay(stops, activeIdx, state.showMapThread)
    if ns.Hud and ns.Hud.Refresh then ns.Hud.Refresh() end
end

function ns.SelectStopByKey(key, alsoPin)
    if not key then return end
    state.mode = "ROUTE"
    state.selectedStopKey = key
    local stId = tonumber(key:match("^(%d+)_"))
    if stId then state.stageId = stId end
    saveNavState()
    if mainFrame and mainFrame:IsShown() then refreshUI() else updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey) end
    if alsoPin then
        local rows = getVisibleStagesEntries(state.stageId)
        for i = 1, #rows do
            local r = rows[i]
            if r.key == key and r.stop then
                ns.MapPin.Set(r.stop.m, r.stop.x, r.stop.y, r.stop.nn)
                break
            end
        end
    end
end

local function getTotalRemainingRouteSummary()
    local remQ, remRep = 0, 0
    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        if not (state.onlyMyLevel and st.isHigh) then
            for zi = 1, #(st.zones or {}) do
                local zone = st.zones[zi]
                for si = 1, #(zone.stops or {}) do
                    local stop = zone.stops[si]
                    for qi = 1, #(stop.q or {}) do
                        local qid = stop.q[qi]
                        local w = ns.WRITS[qid]
                        if w and not U.IsQuestCompleted(qid) and not U.IsSkipped(qid) then
                            remQ = remQ + 1
                            remRep = remRep + (w.rep or 0)
                        end
                    end
                end
            end
        end
    end
    return remQ, remRep
end

local function collectPlannerData()
    local stats = {
        doneTotal = 0, total = 0,
        doneR1 = 0, totalR1 = 0,
        doneR2 = 0, totalR2 = 0,
        doneR3 = 0, totalR3 = 0,
        planCount = 0, planRep = 0, planReady = 0, planCost = 0, planUnknownCost = 0,
    }
    local entries = {}

    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        for zi = 1, #(st.zones or {}) do
            local zone = st.zones[zi]
            for pi = 1, #(zone.stops or {}) do
                local stop = zone.stops[pi]
                local clusterSize = #(stop.q or {})
                for qi = 1, clusterSize do
                    local qid = stop.q[qi]
                    local w = ns.WRITS[qid]
                    if w then
                        local done = U.IsQuestCompleted(qid)
                        local skipped = U.IsSkipped(qid)
                        local planned = (not skipped) and U.IsPlanned(qid)
                        local haveW = U.GetItemCount(w.w)
                        local needI = w.qty or 1
                        local haveI = U.GetItemCount(w.item)
                        local ready = (not done) and (not skipped) and (haveW >= 1) and (haveI >= needI)

                        stats.total = stats.total + 1
                        if w.r == 1 then
                            stats.totalR1 = stats.totalR1 + 1
                            if done then stats.doneR1 = stats.doneR1 + 1 end
                        elseif w.r == 2 then
                            stats.totalR2 = stats.totalR2 + 1
                            if done then stats.doneR2 = stats.doneR2 + 1 end
                        else
                            stats.totalR3 = stats.totalR3 + 1
                            if done then stats.doneR3 = stats.doneR3 + 1 end
                        end
                        if done then stats.doneTotal = stats.doneTotal + 1 end

                        local est, estComplete = 0, false
                        local c100 = nil
                        if ns.Auction and ns.Auction.GetBundleEstimate then
                            est, estComplete = ns.Auction.GetBundleEstimate(w)
                            c100 = ns.Auction.GetCostPer100Rep and ns.Auction.GetCostPer100Rep(w) or nil
                        end

                        if planned and not done then
                            stats.planCount = stats.planCount + 1
                            stats.planRep = stats.planRep + (w.rep or 0)
                            if ready then stats.planReady = stats.planReady + 1 end
                            if est and est > 0 then stats.planCost = stats.planCost + est end
                            if not estComplete and not ready then stats.planUnknownCost = stats.planUnknownCost + 1 end
                        end

                        local include = false
                        if not skipped then
                            if state.plannerFilter == "PLAN" then
                                include = planned and (not done)
                            elseif state.plannerFilter == "READY" then
                                include = ready
                            elseif state.plannerFilter == "TODO" then
                                include = (not done) and not (state.onlyMyLevel and st.isHigh)
                            elseif state.plannerFilter == "DONE" then
                                include = done
                            end
                        end

                        if include and state.jackpotsOnly and clusterSize < 3 then include = false end

                        if include then
                            entries[#entries + 1] = {
                                w = w, st = st, zone = zone, stop = stop,
                                done = done, planned = planned, ready = ready,
                                haveW = haveW, haveI = haveI, needI = needI,
                                est = est, c100 = c100, clusterSize = clusterSize,
                            }
                        end
                    end
                end
            end
        end
    end

    if state.plannerSortProfit then
        table.sort(entries, function(a, b)
            if a.ready ~= b.ready then return a.ready end
            local pa, pb = a.c100, b.c100
            if (pa == nil) ~= (pb == nil) then return pa ~= nil end
            if pa and pb and pa ~= pb then return pa < pb end
            if a.clusterSize ~= b.clusterSize then return a.clusterSize > b.clusterSize end
            return a.w.q < b.w.q
        end)
    end

    return stats, entries
end

-- Auto-Plan cheapest to reach next standing cap
local function autoPlanCheapestToNextTier()
    local _, curSt, curInTier, curMax = U.GetFactionStanding()
    local needed = math.max(100, (curMax and curMax > 0 and (curMax - curInTier)) or 3000)
    local candidates = {}

    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        if not (state.onlyMyLevel and st.isHigh) then
            for zi = 1, #(st.zones or {}) do
                local z = st.zones[zi]
                for pi = 1, #(z.stops or {}) do
                    local stop = z.stops[pi]
                    local clusterSize = #(stop.q or {})
                    for qi = 1, clusterSize do
                        local qid = stop.q[qi]
                        local w = ns.WRITS[qid]
                        if w and not U.IsQuestCompleted(qid) and not U.IsSkipped(qid) then
                            local est = (ns.Auction and ns.Auction.GetBundleEstimate) and ns.Auction.GetBundleEstimate(w) or nil
                            local c100 = (ns.Auction and ns.Auction.GetCostPer100Rep) and ns.Auction.GetCostPer100Rep(w) or nil
                            local ready = (U.GetOwnedOrBoughtCount(w.w) >= 1 and U.GetOwnedOrBoughtCount(w.item) >= (w.qty or 1))
                            -- Скор: уже готовые (0) -> с известной ценой/100 реп -> джекпоты без цены
                            local score = ready and -1 or (c100 or (99999999 - clusterSize * 10000 - (w.rep or 0)))
                            candidates[#candidates + 1] = { w = w, score = score }
                        end
                    end
                end
            end
        end
    end

    table.sort(candidates, function(a, b) return a.score < b.score end)

    wipe(U.GetCharPlan())
    local gained, cnt = 0, 0
    for i = 1, #candidates do
        if gained >= needed then break end
        U.SetPlanned(candidates[i].w.q, true)
        gained = gained + (candidates[i].w.rep or 0)
        cnt = cnt + 1
    end

    state.mode = "PLANNER"
    state.plannerFilter = "PLAN"
    state.plannerSortProfit = true
    print(string.format("|cffffd100Авто-план:|r выбрано %d самых выгодных заказов (+%d реп., цель до след. ступени: %d).", cnt, gained, needed))
    U.RefreshAll()
end

-- Text Shopping List modal
local function buildShoppingText(allSafe)
    local missingWrits = {}
    local missingItems = {}
    local stagesToScan = {}
    if allSafe then
        for i = 1, #(ns.ROUTE_STAGES or {}) do
            local st = ns.ROUTE_STAGES[i]
            if not (state.onlyMyLevel and st.isHigh) then stagesToScan[#stagesToScan + 1] = st end
        end
    else
        for i = 1, #(ns.ROUTE_STAGES or {}) do
            if ns.ROUTE_STAGES[i].id == state.stageId then stagesToScan[#stagesToScan + 1] = ns.ROUTE_STAGES[i] break end
        end
    end

    for si = 1, #stagesToScan do
        local st = stagesToScan[si]
        for zi = 1, #(st.zones or {}) do
            local zone = st.zones[zi]
            for pi = 1, #(zone.stops or {}) do
                local stop = zone.stops[pi]
                if (not state.jackpotsOnly) or (#stop.q >= 3) then
                    for qi = 1, #(stop.q or {}) do
                        local qid = stop.q[qi]
                        local w = ns.WRITS[qid]
                        if w and not U.IsQuestCompleted(qid) and not U.IsSkipped(qid) then
                            if not U.IsQuestInLog(qid) and U.GetOwnedOrBoughtCount(w.w) < 1 then
                                missingWrits[#missingWrits + 1] = { id = w.w, name = U.GetItemName(w.w), zone = zone.name }
                            end
                            local needQty = w.qty or 1
                            local haveQty = U.GetOwnedOrBoughtCount(w.item)
                            if haveQty < needQty then
                                local prev = missingItems[w.item]
                                if not prev then
                                    missingItems[w.item] = { id = w.item, name = U.GetItemName(w.item), need = needQty - haveQty }
                                else
                                    prev.need = prev.need + (needQty - haveQty)
                                end
                            end
                        end
                    end
                end
            end
        end
    end

    local out = {}
    out[#out + 1] = allSafe and "=== ЗАКУПКА В ОРГРИММАРЕ (ВСЕ БЕЗОПАСНЫЕ ЭТАПЫ) ===" or ("=== ЗАКУПКА ДЛЯ ЭТАПА " .. tostring(state.stageId) .. " ===")
    out[#out + 1] = ""
    local cntI = 0
    for _ in pairs(missingItems) do cntI = cntI + 1 end
    out[#out + 1] = string.format("-- 1. Предметы для сдачи: %d поз. --", cntI)
    local itemArr = {}
    for _, v in pairs(missingItems) do itemArr[#itemArr + 1] = v end
    table.sort(itemArr, function(a, b) return a.name < b.name end)
    if #itemArr == 0 then
        out[#out + 1] = "  Всё необходимое уже в сумке/банке!"
    else
        for i = 1, #itemArr do
            out[#out + 1] = string.format("  [ ] %s x%d  (ID: %d)", itemArr[i].name, itemArr[i].need, itemArr[i].id)
        end
    end
    out[#out + 1] = ""
    out[#out + 1] = string.format("-- 2. Свитки заказов: %d шт. --", #missingWrits)
    if #missingWrits == 0 then
        out[#out + 1] = "  Все нужные свитки уже в наличии!"
    else
        for i = 1, #missingWrits do
            out[#out + 1] = string.format("  [ ] %s  [%s] (ID: %d)", missingWrits[i].name, missingWrits[i].zone, missingWrits[i].id)
        end
    end
    return table.concat(out, "\n")
end

local function showShoppingWindow(allSafe)
    if not shopFrame then
        shopFrame = U.CreateBox("OrgrimmarWritRouteShopFrame", UIParent)
        shopFrame:SetSize(460, 420)
        shopFrame:SetPoint("CENTER")
        shopFrame:SetFrameStrata("DIALOG")
        shopFrame:EnableMouse(true)
        shopFrame:SetMovable(true)
        shopFrame:RegisterForDrag("LeftButton")
        shopFrame:SetScript("OnDragStart", shopFrame.StartMoving)
        shopFrame:SetScript("OnDragStop", shopFrame.StopMovingOrSizing)
        U.ApplyDarkBackdrop(shopFrame, 0.08, 0.07, 0.06, 0.96, 0.78, 0.62, 0.28)
        tinsert(UISpecialFrames, "OrgrimmarWritRouteShopFrame")

        local title = shopFrame:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
        title:SetPoint("TOPLEFT", 14, -12)
        title:SetText("|cffffd100Текстовый список закупок|r")

        local close = CreateFrame("Button", nil, shopFrame, "UIPanelCloseButton")
        close:SetPoint("TOPRIGHT", -4, -4)

        local hint = shopFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
        hint:SetPoint("TOPLEFT", 14, -34)
        hint:SetText("Выделите текст (Ctrl+A) и скопируйте (Ctrl+C). Удобнее покупать через «Окно АХ».")

        local sf = CreateFrame("ScrollFrame", "OrgrimmarWritRouteShopScroll", shopFrame, "UIPanelScrollFrameTemplate")
        sf:SetPoint("TOPLEFT", 14, -54)
        sf:SetPoint("BOTTOMRIGHT", -32, 46)

        local eb = CreateFrame("EditBox", nil, sf)
        eb:SetMultiLine(true)
        eb:SetAutoFocus(false)
        eb:SetFontObject("ChatFontNormal")
        eb:SetWidth(400)
        eb:SetScript("OnEscapePressed", function(self) self:ClearFocus() end)
        sf:SetScrollChild(eb)
        shopFrame.editBox = eb

        local bStage = U.CreateGoldButton(shopFrame, 195, 24, "Только текущий этап")
        bStage:SetPoint("BOTTOMLEFT", 14, 12)
        bStage:SetScript("OnClick", function()
            shopFrame.allSafe = false
            shopFrame.editBox:SetText(buildShoppingText(false))
        end)

        local bAll = U.CreateGoldButton(shopFrame, 215, 24, "Все безопасные этапы (1-4)")
        bAll:SetPoint("BOTTOMRIGHT", -14, 12)
        bAll:SetScript("OnClick", function()
            shopFrame.allSafe = true
            shopFrame.editBox:SetText(buildShoppingText(true))
        end)
    end

    shopFrame.allSafe = (allSafe == true)
    shopFrame.editBox:SetText(buildShoppingText(shopFrame.allSafe))
    shopFrame:Show()
end

local function collectStageStops(stId)
    local out = {}
    local rows = getVisibleStagesEntries(stId)
    for i = 1, #rows do
        local r = rows[i]
        if r.kind == "stop" and (r.rem or 0) > 0 then
            out[#out + 1] = r
        end
    end
    return out
end

local function findNextIncompleteStop(afterKey)
    local aSt, aZi, aSi = tostring(afterKey or ""):match("^(%d+)_(%d+)_(%d+)$")
    aSt = tonumber(aSt)
    aZi = tonumber(aZi)
    aSi = tonumber(aSi)

    -- 1. Пока в текущем этапе остались несданные точки — остаёмся в текущем этапе
    if state.stageId and state.stageId >= 1 then
        local curStops = collectStageStops(state.stageId)
        if #curStops > 0 then
            if aSt == state.stageId and aZi and aSi then
                for i = 1, #curStops do
                    local r = curStops[i]
                    local zi, si = r.zi or 0, r.si or 0
                    if (zi > aZi) or (zi == aZi and si > aSi) then
                        return state.stageId, r
                    end
                end
            end
            return state.stageId, curStops[1]
        end
    end

    -- 2. Иначе ищем следующий этап по порядку маршрута
    local order = { 1, 2, 3, 4 }
    if not state.onlyMyLevel then order[#order + 1] = 5 end

    local startIdx = 0
    for i = 1, #order do
        if order[i] == state.stageId then startIdx = i break end
    end

    for pass = 1, #order do
        local stId = order[((startIdx + pass - 1) % #order) + 1]
        if stId ~= state.stageId then
            local stops = collectStageStops(stId)
            if #stops > 0 then
                return stId, stops[1]
            end
        end
    end
    return nil, nil
end

local function selectNextIncompleteAndPin(silentMapOpen)
    local nextStage, nextRow = findNextIncompleteStop(state.selectedStopKey)
    if not nextRow then
        print("|cffffd100Маршрут торговцев:|r по текущим фильтрам все задания выполнены!")
        return
    end
    state.stageId = nextStage
    state.selectedStopKey = nextRow.key
    saveNavState()
    if not silentMapOpen then
        state.mode = "ROUTE"
        ns.MapPin.Set(nextRow.stop.m, nextRow.stop.x, nextRow.stop.y, string.format("%s (%d квестов)", nextRow.stop.nn, nextRow.rem))
    else
        print(string.format("|cffffd100[Авто-маршрут]|r Следующая точка: %s — %s (%.1f, %.1f)",
            nextRow.zone.name, nextRow.stop.nn, nextRow.stop.x * 100, nextRow.stop.y * 100))
    end
    U.RefreshAll()
    updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey)
end

function ns.GetActiveStopForHud()
    local rows = getVisibleStagesEntries(state.stageId)
    local stopCount, activeIdx, activeEntry = 0, 0, nil
    for i = 1, #rows do
        local r = rows[i]
        if r.kind == "stop" or r.kind == "intro" then
            stopCount = stopCount + 1
            if r.key == state.selectedStopKey or (not state.selectedStopKey and activeIdx == 0) then
                activeIdx = stopCount
                activeEntry = r
            end
        end
    end
    if not activeEntry and stopCount > 0 then
        for i = 1, #rows do
            if rows[i].kind == "stop" or rows[i].kind == "intro" then
                activeEntry = rows[i]
                activeIdx = 1
                state.selectedStopKey = activeEntry.key
                saveNavState()
                break
            end
        end
    end
    return activeEntry, activeIdx, stopCount, state.stageId
end

function ns.SelectNextStop()
    selectNextIncompleteAndPin(false)
end

function ns.SkipCurrentHudStop()
    local entry = ns.GetActiveStopForHud and ns.GetActiveStopForHud()
    if not entry or not entry.stop then
        print("|cffffd100Скип точки:|r нет активной точки маршрута.")
        return
    end
    local cnt = U.SkipStop(entry.stop, "Скип с мини-окна: " .. tostring(entry.stop.nn or "?"))
    print(string.format("|cffffd100[Скип навсегда]|r %s (%d квестов убрано в «4. Пропущено»).", tostring(entry.stop.nn), cnt))
    selectNextIncompleteAndPin(true)
    U.RefreshAll()
end

local function addVisibleStageToPlan()
    if state.stageId == 0 then return end
    local rows = getVisibleStagesEntries(state.stageId)
    local added = 0
    for i = 1, #rows do
        local r = rows[i]
        if r.kind == "stop" then
            for qi = 1, #(r.stop.q or {}) do
                local qid = r.stop.q[qi]
                if not U.IsQuestCompleted(qid) and not U.IsSkipped(qid) and not U.IsPlanned(qid) then
                    U.SetPlanned(qid, true)
                    added = added + 1
                end
            end
        end
    end
    print(string.format("|cffffd100План обновлён:|r добавлено %d заказов из этапа %d.", added, state.stageId))
    U.RefreshAll()
end

local function bulkPlanAction(kind)
    if kind == "CLEAR" then
        wipe(U.GetCharPlan())
        U.RefreshAll()
        return
    end
    local added = 0
    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        if not (state.onlyMyLevel and st.isHigh) then
            for zi = 1, #(st.zones or {}) do
                local zone = st.zones[zi]
                for pi = 1, #(zone.stops or {}) do
                    local stop = zone.stops[pi]
                    if kind == "SAFE" or (#stop.q >= 3) then
                        for qi = 1, #(stop.q or {}) do
                            local qid = stop.q[qi]
                            if not U.IsQuestCompleted(qid) and not U.IsSkipped(qid) and not U.IsPlanned(qid) then
                                U.SetPlanned(qid, true)
                                added = added + 1
                            end
                        end
                    end
                end
            end
        end
    end
    print(string.format("|cffffd100План обновлён:|r добавлено %d заказов.", added))
    U.RefreshAll()
end

local function buildMainUI()
    if mainFrame then return end

    mainFrame = U.CreateBox("OrgrimmarWritRouteFrame", UIParent)
    mainFrame:SetSize(760, 586)
    mainFrame:SetPoint("CENTER")
    mainFrame:SetFrameStrata("HIGH")
    mainFrame:EnableMouse(true)
    mainFrame:SetMovable(true)
    mainFrame:SetClampedToScreen(true)
    mainFrame:RegisterForDrag("LeftButton")
    mainFrame:SetScript("OnDragStart", mainFrame.StartMoving)
    mainFrame:SetScript("OnDragStop", mainFrame.StopMovingOrSizing)
    U.ApplyDarkBackdrop(mainFrame, 0.08, 0.07, 0.06, 0.96, 0.78, 0.62, 0.28)
    tinsert(UISpecialFrames, "OrgrimmarWritRouteFrame")

    local close = CreateFrame("Button", nil, mainFrame, "UIPanelCloseButton")
    close:SetPoint("TOPRIGHT", -4, -4)

    mainFrame.title = mainFrame:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
    mainFrame.title:SetPoint("TOPLEFT", 14, -10)
    mainFrame.title:SetText("|cffffd100Близкие Тралла — Маршрут, Планировщик, АХ и Ящики|r")

    mainFrame.btnToggleHud = U.CreateGoldButton(mainFrame, 152, 20, "Под картой: ВКЛ")
    mainFrame.btnToggleHud:SetPoint("TOPRIGHT", -36, -8)
    mainFrame.btnToggleHud:SetScript("OnClick", function()
        if ns.Hud and ns.Hud.Toggle then ns.Hud.Toggle() end
    end)

    mainFrame.repLabel = mainFrame:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.repLabel:SetPoint("TOPLEFT", 14, -30)
    mainFrame.repLabel:SetWidth(732)
    mainFrame.repLabel:SetJustifyH("LEFT")

    -- Mode Switcher (5 tabs) + AH Button
    mainFrame.btnModeGuide = U.CreateGoldButton(mainFrame, 80, 24, "0. Гайд")
    mainFrame.btnModeGuide:SetPoint("TOPLEFT", 14, -50)
    mainFrame.btnModeGuide:SetScript("OnClick", function() state.mode = "GUIDE" refreshUI() end)

    mainFrame.btnModeRoute = U.CreateGoldButton(mainFrame, 96, 24, "1. Маршрут")
    mainFrame.btnModeRoute:SetPoint("TOPLEFT", 98, -50)
    mainFrame.btnModeRoute:SetScript("OnClick", function() state.mode = "ROUTE" refreshUI() end)

    mainFrame.btnModePlanner = U.CreateGoldButton(mainFrame, 108, 24, "2. Планировщик")
    mainFrame.btnModePlanner:SetPoint("TOPLEFT", 198, -50)
    mainFrame.btnModePlanner:SetScript("OnClick", function() state.mode = "PLANNER" refreshUI() end)

    mainFrame.btnModeCrates = U.CreateGoldButton(mainFrame, 114, 24, "3. Ящики/Накл.")
    mainFrame.btnModeCrates:SetPoint("TOPLEFT", 310, -50)
    mainFrame.btnModeCrates:SetScript("OnClick", function() state.mode = "CRATES" refreshUI() end)

    mainFrame.btnModeSkipped = U.CreateGoldButton(mainFrame, 132, 24, "4. Пропущено (0)")
    mainFrame.btnModeSkipped:SetPoint("TOPLEFT", 428, -50)
    mainFrame.btnModeSkipped:SetScript("OnClick", function() state.mode = "SKIPPED" refreshUI() end)

    mainFrame.btnOpenAH = U.CreateGoldButton(mainFrame, 162, 24, "Окно АХ (Скуп)")
    mainFrame.btnOpenAH:SetPoint("TOPRIGHT", -14, -50)
    mainFrame.btnOpenAH:SetScript("OnClick", function() if ns.Auction and ns.Auction.Show then ns.Auction.Show() end end)

    -- 5 Global Checkboxes
    local function makeCheck(x, y, label, onClick)
        local cb = CreateFrame("CheckButton", nil, mainFrame, "UICheckButtonTemplate")
        cb:SetSize(20, 20)
        cb:SetPoint("TOPLEFT", x, y)
        local fs = cb:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
        fs:SetPoint("LEFT", cb, "RIGHT", 2, 0)
        fs:SetText(label)
        cb:SetScript("OnClick", function(self)
            onClick(self:GetChecked() and true or false)
            refreshUI()
        end)
        return cb
    end

    mainFrame.chkLow = makeCheck(12, -78, "До 49 ур. (без R3)", function(v)
        state.onlyMyLevel = v
        OrgrimmarWritRouteDB.onlyMyLevel = v
        if v and state.stageId == 5 then
            state.stageId = 1
            state.selectedStopKey = nil
            saveNavState()
        end
        if ns.Auction and ns.Auction.Refresh then ns.Auction.Refresh() end
        if ns.CratesCalc and ns.CratesCalc.Refresh then ns.CratesCalc.Refresh() end
    end)
    mainFrame.chkHide = makeCheck(152, -78, "Скрыть сданные", function(v)
        state.hideCompleted = v
        OrgrimmarWritRouteDB.hideCompleted = v
    end)
    mainFrame.chkJackpot = makeCheck(288, -78, "Джекпоты 3+", function(v)
        state.jackpotsOnly = v
    end)
    mainFrame.chkThread = makeCheck(402, -78, "Нить на карте", function(v)
        state.showMapThread = v
        OrgrimmarWritRouteDB.showMapThread = v
        updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey)
    end)
    mainFrame.chkAutoTurn = makeCheck(526, -78, "Авто-сдача у NPC (Shift=пауза)", function(v)
        state.autoTurnIn = v
        OrgrimmarWritRouteDB.autoTurnIn = v
    end)

    -- ========== PANEL A: ROUTE MODE ==========
    local pnlRoute = CreateFrame("Frame", nil, mainFrame)
    pnlRoute:SetPoint("TOPLEFT", 14, -104)
    pnlRoute:SetPoint("BOTTOMRIGHT", -14, 10)
    mainFrame.pnlRoute = pnlRoute

    mainFrame.stageButtons = {}
    local tabSpecs = {
        { id=0, w=108, txt="0: Старт (+9к)" },
        { id=1, w=118, txt="1: Калим. С" },
        { id=2, w=118, txt="2: Калим. Ю" },
        { id=3, w=114, txt="3: ВК Юг" },
        { id=4, w=118, txt="4: ВК Север" },
        { id=5, w=130, txt="5: 50+ (R3)" },
    }
    local tx = 0
    for i = 1, #tabSpecs do
        local sp = tabSpecs[i]
        local b = U.CreateGoldButton(pnlRoute, sp.w, 24, sp.txt)
        b:SetPoint("TOPLEFT", tx, 0)
        b:SetScript("OnClick", function()
            state.stageId = sp.id
            state.selectedStopKey = nil
            saveNavState()
            refreshUI()
        end)
        mainFrame.stageButtons[sp.id] = b
        tx = tx + sp.w + 5
    end

    -- Logistics Bar (Mage Portals vs Zeppelin + Known Flight Masters)
    local logBox = U.CreateBox(nil, pnlRoute)
    logBox:SetPoint("TOPLEFT", 0, -28)
    logBox:SetSize(732, 74)
    U.ApplyDarkBackdrop(logBox, 0.06, 0.06, 0.08, 0.92, 0.45, 0.62, 0.78)

    mainFrame.btnPreferPortal = U.CreateGoldButton(logBox, 140, 22, "Портал мага: ВКЛ")
    mainFrame.btnPreferPortal:SetPoint("TOPLEFT", 8, -7)
    mainFrame.btnPreferPortal:SetScript("OnClick", function()
        state.preferPortals = not state.preferPortals
        OrgrimmarWritRouteDB.preferPortals = state.preferPortals
        refreshUI()
    end)

    mainFrame.btnAskPortal = U.CreateGoldButton(logBox, 140, 22, "Запрос портала (/2)")
    mainFrame.btnAskPortal:SetPoint("TOPLEFT", 8, -32)
    mainFrame.btnAskPortal:SetScript("OnClick", function()
        local logInfo = ns.STAGE_LOGISTICS and ns.STAGE_LOGISTICS[state.stageId]
        local msg = logInfo and logInfo.portalChat or ""
        if msg == "" then
            print("|cffffd100Логистика:|r для этого этапа портал мага не требуется.")
            return
        end
        if ChatFrame_OpenChat then
            pcall(ChatFrame_OpenChat, "/2 " .. msg)
        end
        print("|cffffd100[Текст для поиска мага]:|r " .. msg)
    end)

    mainFrame.lblLogistics = logBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.lblLogistics:SetPoint("TOPLEFT", 156, -7)
    mainFrame.lblLogistics:SetWidth(568)
    mainFrame.lblLogistics:SetJustifyH("LEFT")

    mainFrame.lblTaxis = logBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.lblTaxis:SetPoint("BOTTOMLEFT", 8, 6)
    mainFrame.lblTaxis:SetWidth(716)
    mainFrame.lblTaxis:SetJustifyH("LEFT")

    -- Left list + Right details
    local leftBox = U.CreateBox(nil, pnlRoute)
    leftBox:SetPoint("TOPLEFT", 0, -108)
    leftBox:SetSize(278, 326)
    U.ApplyDarkBackdrop(leftBox, 0.05, 0.04, 0.04, 0.9, 0.45, 0.36, 0.2)

    local leftScroll = CreateFrame("ScrollFrame", "OrgrimmarWritRouteLeftScroll", leftBox, "UIPanelScrollFrameTemplate")
    leftScroll:SetPoint("TOPLEFT", 6, -6)
    leftScroll:SetPoint("BOTTOMRIGHT", -26, 6)

    local leftChild = CreateFrame("Frame", nil, leftScroll)
    leftChild:SetSize(244, 10)
    leftScroll:SetScrollChild(leftChild)
    mainFrame.leftChild = leftChild
    mainFrame.leftRows = {}

    local rightBox = U.CreateBox(nil, pnlRoute)
    rightBox:SetPoint("TOPLEFT", 286, -108)
    rightBox:SetSize(446, 326)
    U.ApplyDarkBackdrop(rightBox, 0.05, 0.04, 0.04, 0.9, 0.45, 0.36, 0.2)

    mainFrame.detTitle = rightBox:CreateFontString(nil, "OVERLAY", "GameFontNormalLarge")
    mainFrame.detTitle:SetPoint("TOPLEFT", 10, -10)
    mainFrame.detTitle:SetWidth(328)
    mainFrame.detTitle:SetJustifyH("LEFT")
    U.SetSingleLine(mainFrame.detTitle)

    mainFrame.btnSkipStop = U.CreateGoldButton(rightBox, 92, 20, "Скип точку")
    mainFrame.btnSkipStop:SetPoint("TOPRIGHT", -10, -8)
    mainFrame.btnSkipStop:SetScript("OnClick", function()
        local entry = mainFrame.selectedEntry
        if not entry or not entry.stop then return end
        local cnt = U.SkipStop(entry.stop, "Точка: " .. tostring(entry.stop.nn or "?"))
        print(string.format("|cffffd100[Скип навсегда]|r %s (%d квестов в «4. Пропущено»).", tostring(entry.stop.nn), cnt))
        selectNextIncompleteAndPin(true)
        U.RefreshAll()
    end)

    mainFrame.detTravel = rightBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.detTravel:SetPoint("TOPLEFT", 10, -34)
    mainFrame.detTravel:SetWidth(426)
    mainFrame.detTravel:SetJustifyH("LEFT")

    local detScroll = CreateFrame("ScrollFrame", "OrgrimmarWritRouteRightScroll", rightBox, "UIPanelScrollFrameTemplate")
    detScroll:SetPoint("TOPLEFT", 8, -94)
    detScroll:SetPoint("BOTTOMRIGHT", -26, 8)

    local detChild = CreateFrame("Frame", nil, detScroll)
    detChild:SetSize(408, 10)
    detScroll:SetScrollChild(detChild)
    mainFrame.detChild = detChild
    mainFrame.detRows = {}

    local btnPin = U.CreateGoldButton(pnlRoute, 174, 28, "Метка на карте")
    btnPin:SetPoint("BOTTOMLEFT", 0, 2)
    btnPin:SetScript("OnClick", function()
        if mainFrame.selectedEntry then
            local e = mainFrame.selectedEntry
            ns.MapPin.Set(e.m, e.x, e.y, e.nn)
            updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey)
        end
    end)

    local btnNext = U.CreateGoldButton(pnlRoute, 176, 28, "След. несданная ->")
    btnNext:SetPoint("BOTTOMLEFT", 180, 2)
    btnNext:SetScript("OnClick", function() selectNextIncompleteAndPin(false) end)

    local btnAddStagePlan = U.CreateGoldButton(pnlRoute, 176, 28, "+ Весь этап в план")
    btnAddStagePlan:SetPoint("BOTTOMLEFT", 362, 2)
    btnAddStagePlan:SetScript("OnClick", addVisibleStageToPlan)

    local btnShopTxt = U.CreateGoldButton(pnlRoute, 184, 28, "Текст для чата (АХ)")
    btnShopTxt:SetPoint("BOTTOMRIGHT", 0, 2)
    btnShopTxt:SetScript("OnClick", function() showShoppingWindow(false) end)

    -- ========== PANEL B: PLANNER MODE ==========
    local pnlPlan = CreateFrame("Frame", nil, mainFrame)
    pnlPlan:SetPoint("TOPLEFT", 14, -104)
    pnlPlan:SetPoint("BOTTOMRIGHT", -14, 10)
    pnlPlan:Hide()
    mainFrame.pnlPlan = pnlPlan

    local sumBox = U.CreateBox(nil, pnlPlan)
    sumBox:SetPoint("TOPLEFT", 0, 0)
    sumBox:SetSize(732, 60)
    U.ApplyDarkBackdrop(sumBox, 0.06, 0.05, 0.04, 0.92, 0.65, 0.50, 0.22)

    mainFrame.planStats1 = sumBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.planStats1:SetPoint("TOPLEFT", 10, -8)
    mainFrame.planStats1:SetWidth(712)
    mainFrame.planStats1:SetJustifyH("LEFT")

    mainFrame.planStats2 = sumBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.planStats2:SetPoint("TOPLEFT", 10, -25)
    mainFrame.planStats2:SetWidth(712)
    mainFrame.planStats2:SetJustifyH("LEFT")

    mainFrame.planStats3 = sumBox:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.planStats3:SetPoint("TOPLEFT", 10, -42)
    mainFrame.planStats3:SetWidth(712)
    mainFrame.planStats3:SetJustifyH("LEFT")

    mainFrame.planFilterBtns = {}
    local pFilters = {
        { id="PLAN",  w=104, txt="План (*)" },
        { id="READY", w=134, txt="Готово в сумке" },
        { id="TODO",  w=112, txt="Невыполн." },
        { id="DONE",  w=108, txt="Выполн. (OK)" },
    }
    local px = 0
    for i = 1, #pFilters do
        local pf = pFilters[i]
        local b = U.CreateGoldButton(pnlPlan, pf.w, 24, pf.txt)
        b:SetPoint("TOPLEFT", px, -66)
        b:SetScript("OnClick", function()
            state.plannerFilter = pf.id
            refreshUI()
        end)
        mainFrame.planFilterBtns[pf.id] = b
        px = px + pf.w + 5
    end

    mainFrame.btnPlanSort = U.CreateGoldButton(pnlPlan, 140, 24, "Сорт: Маршрут")
    mainFrame.btnPlanSort:SetPoint("TOPLEFT", px, -66)
    mainFrame.btnPlanSort:SetScript("OnClick", function()
        state.plannerSortProfit = not state.plannerSortProfit
        refreshUI()
    end)

    local btnPlanAH = U.CreateGoldButton(pnlPlan, 114, 24, "Купить на АХ")
    btnPlanAH:SetPoint("TOPRIGHT", 0, -66)
    btnPlanAH:SetScript("OnClick", function()
        if ns.Auction and ns.Auction.Show then ns.Auction.Show("PLAN") end
    end)

    local planListBox = U.CreateBox(nil, pnlPlan)
    planListBox:SetPoint("TOPLEFT", 0, -96)
    planListBox:SetSize(732, 338)
    U.ApplyDarkBackdrop(planListBox, 0.05, 0.04, 0.04, 0.9, 0.45, 0.36, 0.2)

    local planScroll = CreateFrame("ScrollFrame", "OrgrimmarWritRoutePlanScroll", planListBox, "UIPanelScrollFrameTemplate")
    planScroll:SetPoint("TOPLEFT", 6, -6)
    planScroll:SetPoint("BOTTOMRIGHT", -26, 6)

    local planChild = CreateFrame("Frame", nil, planScroll)
    planChild:SetSize(698, 10)
    planScroll:SetScrollChild(planChild)
    mainFrame.planChild = planChild
    mainFrame.planRows = {}

    local btnAutoCheap = U.CreateGoldButton(pnlPlan, 224, 28, "Авто-план дешёвых до ступени")
    btnAutoCheap:SetPoint("BOTTOMLEFT", 0, 2)
    btnAutoCheap:SetScript("OnClick", autoPlanCheapestToNextTier)

    local btnBulkJack = U.CreateGoldButton(pnlPlan, 166, 28, "+ Джекпоты (3+)")
    btnBulkJack:SetPoint("BOTTOMLEFT", 230, 2)
    btnBulkJack:SetScript("OnClick", function() bulkPlanAction("JACKPOTS") end)

    local btnBulkSafe = U.CreateGoldButton(pnlPlan, 166, 28, "+ Все 45 ур. в план")
    btnBulkSafe:SetPoint("BOTTOMLEFT", 402, 2)
    btnBulkSafe:SetScript("OnClick", function() bulkPlanAction("SAFE") end)

    local btnBulkClear = U.CreateGoldButton(pnlPlan, 156, 28, "Очистить план")
    btnBulkClear:SetPoint("BOTTOMRIGHT", 0, 2)
    btnBulkClear:SetScript("OnClick", function() bulkPlanAction("CLEAR") end)

    -- ========== PANEL C: CRATES & FORGED RECEIPTS ==========
    if ns.CratesCalc and ns.CratesCalc.BuildPanel then
        mainFrame.pnlCrates = ns.CratesCalc.BuildPanel(mainFrame)
    end

    -- ========== PANEL D: SKIPPED ORDERS ==========
    local pnlSkipped = CreateFrame("Frame", nil, mainFrame)
    pnlSkipped:SetPoint("TOPLEFT", 14, -104)
    pnlSkipped:SetPoint("BOTTOMRIGHT", -14, 10)
    pnlSkipped:Hide()
    mainFrame.pnlSkipped = pnlSkipped

    local skipTop = U.CreateBox(nil, pnlSkipped)
    skipTop:SetPoint("TOPLEFT", 0, 0)
    skipTop:SetSize(732, 36)
    U.ApplyDarkBackdrop(skipTop, 0.06, 0.05, 0.04, 0.92, 0.65, 0.50, 0.22)

    mainFrame.skipSummary = skipTop:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
    mainFrame.skipSummary:SetPoint("LEFT", 10, 0)
    mainFrame.skipSummary:SetWidth(586)
    mainFrame.skipSummary:SetJustifyH("LEFT")
    U.SetSingleLine(mainFrame.skipSummary)

    local btnRestoreAll = U.CreateGoldButton(skipTop, 124, 24, "Вернуть всё")
    btnRestoreAll:SetPoint("RIGHT", -8, 0)
    btnRestoreAll:SetScript("OnClick", function()
        U.ClearAllSkipped()
        print("|cffffd100Маршрут торговцев:|r все пропущенные заказы возвращены в маршрут.")
        U.RefreshAll()
    end)
    mainFrame.btnRestoreAll = btnRestoreAll

    local skipBox = U.CreateBox(nil, pnlSkipped)
    skipBox:SetPoint("TOPLEFT", 0, -42)
    skipBox:SetSize(732, 420)
    U.ApplyDarkBackdrop(skipBox, 0.05, 0.04, 0.04, 0.9, 0.45, 0.36, 0.2)

    local skipScroll = CreateFrame("ScrollFrame", "OrgrimmarWritRouteSkipScroll", skipBox, "UIPanelScrollFrameTemplate")
    skipScroll:SetPoint("TOPLEFT", 6, -6)
    skipScroll:SetPoint("BOTTOMRIGHT", -26, 6)

    local skipChild = CreateFrame("Frame", nil, skipScroll)
    skipChild:SetSize(698, 10)
    skipScroll:SetScrollChild(skipChild)
    mainFrame.skipChild = skipChild
    mainFrame.skipRows = {}

    -- ========== PANEL 0: STEP-BY-STEP QUICK GUIDE ==========
    local pnlGuide = CreateFrame("Frame", nil, mainFrame)
    pnlGuide:SetPoint("TOPLEFT", 14, -104)
    pnlGuide:SetPoint("BOTTOMRIGHT", -14, 10)
    pnlGuide:Hide()
    mainFrame.pnlGuide = pnlGuide
    if ns.QuickGuide and ns.QuickGuide.Build then
        ns.QuickGuide.Build(pnlGuide, function()
            state.mode = "ROUTE"
            state.stageId = 1
            saveNavState()
            refreshUI()
        end)
    end
end

local function refreshSkippedPanel()
    local skippedMap = U.GetCharSkipped()
    local grouped = {}
    local totalCnt = 0

    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        for zi = 1, #(st.zones or {}) do
            local zone = st.zones[zi]
            local zoneItems = {}
            for pi = 1, #(zone.stops or {}) do
                local stop = zone.stops[pi]
                for qi = 1, #(stop.q or {}) do
                    local qid = stop.q[qi]
                    local info = skippedMap[qid]
                    local w = ns.WRITS[qid]
                    if info and w then
                        totalCnt = totalCnt + 1
                        zoneItems[#zoneItems + 1] = {
                            w = w,
                            stop = stop,
                            reason = type(info) == "table" and info.reason or "Пропущено",
                        }
                    end
                end
            end
            if #zoneItems > 0 then
                grouped[#grouped + 1] = { zone = zone, stage = st, items = zoneItems }
            end
        end
    end

    if mainFrame.btnRestoreAll then mainFrame.btnRestoreAll:SetEnabled(totalCnt > 0) end
    if totalCnt == 0 then
        mainFrame.skipSummary:SetText("|cff888888Пропущенных заказов нет. Жмите «Скип» в маршруте, АХ или мини-окне, чтобы убрать ненужные.|r")
    else
        mainFrame.skipSummary:SetText(string.format("|cffffd100Пропущено навсегда:|r %d заказ(ов) в %d локациях — они скрыты из маршрута и закупки.", totalCnt, #grouped))
    end

    for _, r in pairs(mainFrame.skipRows) do if r then r:Hide() end end

    local sy = 0
    local rowIdx = 0
    for gi = 1, #grouped do
        local g = grouped[gi]
        rowIdx = rowIdx + 1
        local zRow = mainFrame.skipRows[rowIdx]
        if not zRow then
            zRow = CreateFrame("Frame", nil, mainFrame.skipChild)
            zRow:SetSize(696, 26)
            zRow.bg = zRow:CreateTexture(nil, "BACKGROUND")
            zRow.bg:SetAllPoints()
            zRow.txt = zRow:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
            zRow.txt:SetPoint("LEFT", 8, 0)
            zRow.txt:SetWidth(550)
            zRow.txt:SetJustifyH("LEFT")
            U.SetSingleLine(zRow.txt)
            zRow.btn = U.CreateGoldButton(zRow, 124, 20, "Вернуть")
            zRow.btn:SetPoint("RIGHT", -4, 0)
            mainFrame.skipRows[rowIdx] = zRow
        end
        zRow:SetHeight(26)
        zRow:ClearAllPoints()
        zRow:SetPoint("TOPLEFT", 0, -sy)
        zRow.bg:SetColorTexture(0.18, 0.14, 0.08, 0.90)
        zRow.txt:SetText(string.format("|cffffd100%s|r (%s)  •  пропущено: %d", g.zone.name, g.stage.title, #g.items))
        zRow.btn:SetWidth(124)
        zRow.btn:SetText("Вернуть локацию")
        zRow.btn:SetScript("OnClick", function()
            U.RestoreZoneSkipped(g.zone)
            U.RefreshAll()
        end)
        zRow:Show()
        sy = sy + 28

        for ii = 1, #g.items do
            local it = g.items[ii]
            local w = it.w
            rowIdx = rowIdx + 1
            local qRow = mainFrame.skipRows[rowIdx]
            if not qRow then
                qRow = CreateFrame("Frame", nil, mainFrame.skipChild)
                qRow:SetSize(696, 34)
                qRow.bg = qRow:CreateTexture(nil, "BACKGROUND")
                qRow.bg:SetAllPoints()
                qRow.txt = qRow:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
                qRow.txt:SetPoint("LEFT", 12, 0)
                qRow.txt:SetWidth(586)
                qRow.txt:SetJustifyH("LEFT")
                U.SetSingleLine(qRow.txt)
                qRow.btn = U.CreateGoldButton(qRow, 84, 22, "Вернуть")
                qRow.btn:SetPoint("RIGHT", -4, 0)
                mainFrame.skipRows[rowIdx] = qRow
            end
            qRow:SetHeight(34)
            qRow:ClearAllPoints()
            qRow:SetPoint("TOPLEFT", 0, -sy)
            qRow.bg:SetColorTexture(0.11, 0.09, 0.08, 0.86)
            local shortWrit = U.GetItemName(w.w):gsub("^[^:]+:%s*", "")
            local itemName = U.GetItemName(w.item)
            qRow.txt:SetText(string.format("[R%d +%d] |cffffffff%s|r  •  %s (%s)  |cff888888[%s]|r",
                w.r, w.rep, it.stop.nn, shortWrit, itemName, it.reason or "Пропущено"))
            qRow.btn:SetWidth(84)
            qRow.btn:SetText("Вернуть")
            qRow.btn:SetScript("OnClick", function()
                U.SetSkipped(w.q, false)
                U.RefreshAll()
            end)
            qRow:Show()
            sy = sy + 36
        end
    end
    mainFrame.skipChild:SetHeight(math.max(10, sy))
end

local function refreshPlannerPanel()
    local stats, entries = collectPlannerData()
    local _, st, cur, mx = U.GetFactionStanding()

    mainFrame.planStats1:SetText(string.format(
        "|cffffd100Прогресс:|r Выполнено |cff66ff66%d / %d|r   (R1: %d/%d  •  R2: %d/%d  •  R3: %d/%d)",
        stats.doneTotal, stats.total, stats.doneR1, stats.totalR1, stats.doneR2, stats.totalR2, stats.doneR3, stats.totalR3))

    local costStr = (ns.Auction and ns.Auction.FormatCoins) and ns.Auction.FormatCoins(stats.planCost) or "?"
    if stats.planUnknownCost > 0 then costStr = costStr .. string.format(" (+%d без цены)", stats.planUnknownCost) end
    mainFrame.planStats2:SetText(string.format(
        "|cffffd100В плане (*):|r %d шт. (+%d реп.)   |   В сумках: |cff66ff66%d / %d|r   |   Оценка АХ: %s",
        stats.planCount, stats.planRep, stats.planReady, stats.planCount, costStr))

    local nextSt, nextCur, nextMx = forecastStanding(st, cur, mx, stats.planRep)
    mainFrame.planStats3:SetText(string.format(
        "|cff66ccffПрогноз репутации:|r Сейчас: %s (%d/%d)  ->  После плана: |cff66ff66%s (%d/%d)|r",
        U.StandingLabel(st), cur, mx, U.StandingLabel(nextSt), nextCur, nextMx))

    for id, b in pairs(mainFrame.planFilterBtns) do
        if id == state.plannerFilter then b:LockHighlight() else b:UnlockHighlight() end
    end
    mainFrame.btnPlanSort:SetText(state.plannerSortProfit and "Выгода / 100 реп" or "Сорт: Маршрут")

    for i = 1, #mainFrame.planRows do mainFrame.planRows[i]:Hide() end

    local py = 0
    for i = 1, #entries do
        local e = entries[i]
        local w = e.w
        local row = mainFrame.planRows[i]
        if not row then
            row = CreateFrame("Frame", nil, mainFrame.planChild)
            row:SetSize(696, 42)
            row.bg = row:CreateTexture(nil, "BACKGROUND")
            row.bg:SetAllPoints()

            row.btnStar = U.CreateGoldButton(row, 26, 24, "*")
            row.btnStar:SetPoint("LEFT", 4, 0)

            row.l1 = row:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
            row.l1:SetPoint("TOPLEFT", 36, -4)
            row.l1:SetWidth(418)
            row.l1:SetJustifyH("LEFT")
            U.SetSingleLine(row.l1)

            row.l2 = row:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
            row.l2:SetPoint("TOPLEFT", 36, -21)
            row.l2:SetWidth(418)
            row.l2:SetJustifyH("LEFT")
            U.SetSingleLine(row.l2)

            row.btnSkip = U.CreateGoldButton(row, 54, 24, "Скип")
            row.btnSkip:SetPoint("RIGHT", -182, 0)

            row.btnMap = U.CreateGoldButton(row, 84, 24, "Карта")
            row.btnMap:SetPoint("RIGHT", -94, 0)

            row.btnAH = U.CreateGoldButton(row, 84, 24, "В АХ")
            row.btnAH:SetPoint("RIGHT", -4, 0)

            mainFrame.planRows[i] = row
        end
        row:ClearAllPoints()
        row:SetPoint("TOPLEFT", 0, -py)

        row.bg:SetColorTexture(e.done and 0.07 or (e.ready and 0.08 or 0.12), e.done and 0.12 or (e.ready and 0.16 or 0.10), 0.09, 0.88)

        row.btnStar:SetText(e.planned and "|cffffd100*|r" or "|cff888888+|r")
        row.btnStar:SetScript("OnClick", function()
            U.TogglePlanned(w.q)
            U.RefreshAll()
        end)

        row.btnSkip:SetScript("OnClick", function()
            U.SetSkipped(w.q, true, "Планировщик")
            U.RefreshAll()
        end)

        local stTag = e.done and "|cff66ff66[Сдан]|r" or (e.ready and "|cff33ff99[Готов]|r" or "|cffffcc44[Скуп]|r")
        local clTag = (e.clusterSize >= 3) and string.format(" |cff33ff66[%dв1]|r", e.clusterSize) or ""
        row.l1:SetText(string.format("%s  [R%d +%d] %s — %s (%.0f, %.0f)%s",
            stTag, w.r, w.rep, e.zone.name, e.stop.nn, e.stop.x * 100, e.stop.y * 100, clTag))

        local wStr = (e.haveW >= 1) and "|cff66ff66Свиток OK|r" or "|cffff6666Нет свитка|r"
        local iStr = (e.haveI >= e.needI)
            and string.format("|cff66ff66%s %d/%d|r", U.GetItemName(w.item), e.haveI, e.needI)
            or string.format("|cffffbb33%s %d/%d|r", U.GetItemName(w.item), e.haveI, e.needI)
        local priceStr = (ns.Auction and ns.Auction.FormatCoins) and ns.Auction.FormatCoins(e.est) or "?"
        local c100Str = (e.c100 and ns.Auction and ns.Auction.FormatCoins)
            and string.format(" (%s/100р)", ns.Auction.FormatCoins(e.c100)) or ""
        row.l2:SetText(string.format("%s  •  %s  •  АХ: %s%s", wStr, iStr, priceStr, c100Str))

        row.btnMap:SetScript("OnClick", function()
            ns.MapPin.Set(e.stop.m, e.stop.x, e.stop.y, e.stop.nn)
        end)
        row.btnAH:SetScript("OnClick", function()
            if not e.planned and not e.done then U.SetPlanned(w.q, true) end
            if ns.Auction and ns.Auction.Show then ns.Auction.Show("PLAN") end
            U.RefreshAll()
        end)

        row:Show()
        py = py + 44
    end
    mainFrame.planChild:SetHeight(math.max(10, py))
end

refreshUI = function()
    if not mainFrame or not mainFrame:IsShown() then return end

    mainFrame.chkLow:SetChecked(state.onlyMyLevel)
    mainFrame.chkHide:SetChecked(state.hideCompleted)
    mainFrame.chkJackpot:SetChecked(state.jackpotsOnly)
    mainFrame.chkThread:SetChecked(state.showMapThread)
    mainFrame.chkAutoTurn:SetChecked(state.autoTurnIn)
    if mainFrame.btnToggleHud then
        local hudOn = not (OrgrimmarWritRouteDB and OrgrimmarWritRouteDB.showHud == false)
        mainFrame.btnToggleHud:SetText(hudOn and "Под картой: ВКЛ" or "Под картой: ВЫКЛ")
    end

    local facName, st, cur, max = U.GetFactionStanding()
    local remQ, remRep = getTotalRemainingRouteSummary()
    local lvl = U.GetPlayerLevel()
    mainFrame.repLabel:SetText(string.format(
        "|cff66ccff%s:|r %s (%d/%d)   |   Ур.: |cffffd100%d|r   |   По маршруту: |cff66ff66%d квестов (+%d реп.)|r",
        facName, U.StandingLabel(st), cur, max, lvl, remQ, remRep))

    if mainFrame.btnModeSkipped then
        mainFrame.btnModeSkipped:SetText(string.format("4. Пропущено (%d)", U.CountSkipped()))
        mainFrame.btnModeSkipped:UnlockHighlight()
    end

    if mainFrame.btnModeGuide then mainFrame.btnModeGuide:UnlockHighlight() end
    mainFrame.btnModeRoute:UnlockHighlight()
    mainFrame.btnModePlanner:UnlockHighlight()
    mainFrame.btnModeCrates:UnlockHighlight()
    if mainFrame.pnlGuide then mainFrame.pnlGuide:Hide() end
    mainFrame.pnlRoute:Hide()
    mainFrame.pnlPlan:Hide()
    if mainFrame.pnlCrates then mainFrame.pnlCrates:Hide() end
    if mainFrame.pnlSkipped then mainFrame.pnlSkipped:Hide() end

    if state.mode == "GUIDE" then
        if mainFrame.btnModeGuide then mainFrame.btnModeGuide:LockHighlight() end
        if mainFrame.pnlGuide then mainFrame.pnlGuide:Show() end
        if ns.QuickGuide and ns.QuickGuide.Refresh then ns.QuickGuide.Refresh() end
        return
    elseif state.mode == "PLANNER" then
        mainFrame.btnModePlanner:LockHighlight()
        mainFrame.pnlPlan:Show()
        refreshPlannerPanel()
        return
    elseif state.mode == "CRATES" then
        mainFrame.btnModeCrates:LockHighlight()
        if mainFrame.pnlCrates then
            mainFrame.pnlCrates:Show()
            ns.CratesCalc.Refresh()
        end
        return
    elseif state.mode == "SKIPPED" then
        if mainFrame.btnModeSkipped then mainFrame.btnModeSkipped:LockHighlight() end
        if mainFrame.pnlSkipped then
            mainFrame.pnlSkipped:Show()
            refreshSkippedPanel()
        end
        return
    end

    mainFrame.btnModeRoute:LockHighlight()
    mainFrame.pnlRoute:Show()

    for id, b in pairs(mainFrame.stageButtons) do
        if id == state.stageId then b:LockHighlight() else b:UnlockHighlight() end
        if id == 5 then b:SetEnabled(not state.onlyMyLevel) end
    end

    -- Logistics bar text + Flight master node checks
    local logInfo = ns.STAGE_LOGISTICS and ns.STAGE_LOGISTICS[state.stageId]
    mainFrame.btnPreferPortal:SetText(state.preferPortals and "Портал мага: ВКЛ" or "Портал мага: ВЫКЛ")
    if logInfo then
        local txt = state.preferPortals and ("|cff66ccffПортал / Быстрый старт:|r " .. logInfo.portal)
            or ("|cffffd100Дирижабль / Пешком:|r " .. logInfo.zeppelin)
        mainFrame.lblLogistics:SetText(txt)
        mainFrame.btnAskPortal:SetEnabled(logInfo.portalChat ~= nil and logInfo.portalChat ~= "")

        local taxiParts = {}
        for ti = 1, #(logInfo.taxis or {}) do
            local tx = logInfo.taxis[ti]
            local known = U.IsTaxiKnown(tx.keys)
            if known == true then
                taxiParts[#taxiParts + 1] = "|cff66ff66[OK " .. tx.label .. "]|r"
            elseif known == false then
                taxiParts[#taxiParts + 1] = "|cffff6644[X " .. tx.label .. "]|r"
            else
                taxiParts[#taxiParts + 1] = "|cffaaaaaa[? " .. tx.label .. "]|r"
            end
        end
        mainFrame.lblTaxis:SetText("|cffffd100Полётки этапа:|r " .. table.concat(taxiParts, "  ") .. "  |cff777777(откройте распорядителя полётов для сверки)|r")
    end

    local rows = getVisibleStagesEntries(state.stageId)
    local selectedRow = nil
    for i = 1, #rows do
        if rows[i].key == state.selectedStopKey then selectedRow = rows[i] break end
    end
    if not selectedRow then
        for i = 1, #rows do
            if rows[i].kind == "stop" or rows[i].kind == "intro" then
                selectedRow = rows[i]
                state.selectedStopKey = selectedRow.key
                saveNavState()
                break
            end
        end
    end
    mainFrame.selectedEntry = selectedRow

    updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey)

    for i = 1, #mainFrame.leftRows do mainFrame.leftRows[i]:Hide() end

    local y = 0
    for i = 1, #rows do
        local r = rows[i]
        local rowBtn = mainFrame.leftRows[i]
        if not rowBtn then
            rowBtn = CreateFrame("Button", nil, mainFrame.leftChild)
            rowBtn:SetWidth(242)
            rowBtn.bg = rowBtn:CreateTexture(nil, "BACKGROUND")
            rowBtn.bg:SetAllPoints()
            rowBtn.lbl = rowBtn:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
            rowBtn.lbl:SetPoint("TOPLEFT", 6, -4)
            rowBtn.lbl:SetWidth(230)
            rowBtn.lbl:SetJustifyH("LEFT")
            rowBtn.sub = rowBtn:CreateFontString(nil, "OVERLAY", "GameFontDisableSmall")
            rowBtn.sub:SetPoint("TOPLEFT", 6, -18)
            rowBtn.sub:SetWidth(230)
            rowBtn.sub:SetJustifyH("LEFT")
            rowBtn.btnSkipZone = U.CreateGoldButton(rowBtn, 44, 18, "Скип")
            rowBtn.btnSkipZone:SetPoint("RIGHT", -4, 0)
            rowBtn.btnSkipZone:Hide()
            mainFrame.leftRows[i] = rowBtn
        end
        rowBtn:ClearAllPoints()
        rowBtn:SetPoint("TOPLEFT", 0, -y)

        if r.kind == "zone" then
            rowBtn:SetHeight(24)
            rowBtn.bg:SetColorTexture(0.18, 0.14, 0.08, 0.85)
            local warnTag = r.zone.warn and " |cffff6644[!]|r" or ""
            rowBtn.lbl:SetWidth(184)
            rowBtn.lbl:SetText(string.format("|cffffd100%s|r (%s)%s", r.zone.name, r.zone.lvl, warnTag))
            rowBtn.sub:SetText("")
            rowBtn.btnSkipZone:Show()
            rowBtn.btnSkipZone:SetScript("OnClick", function()
                local cnt = U.SkipZone(r.zone)
                print(string.format("|cffffd100[Скип локации]|r %s (%d квестов убрано в «4. Пропущено»).", tostring(r.zone.name), cnt))
                U.RefreshAll()
            end)
            rowBtn:SetScript("OnClick", function() ns.MapPin.Set(r.zone.map, 0.5, 0.5, r.zone.name) end)
            y = y + 26
        elseif r.kind == "intro" then
            rowBtn:SetHeight(38)
            rowBtn.btnSkipZone:Hide()
            rowBtn.lbl:SetWidth(230)
            local sel = (selectedRow and selectedRow.key == r.key)
            rowBtn.bg:SetColorTexture(sel and 0.32 or 0.12, sel and 0.25 or 0.10, sel and 0.12 or 0.08, 0.9)
            rowBtn.lbl:SetText("|cffffd100" .. r.intro.name .. "|r")
            rowBtn.sub:SetText(string.format("|cff66ff66+%d реп.|r  •  %s", r.intro.rep, r.intro.npc))
            rowBtn:SetScript("OnClick", function() state.selectedStopKey = r.key saveNavState() refreshUI() end)
            y = y + 40
        else
            rowBtn:SetHeight(38)
            rowBtn.btnSkipZone:Hide()
            rowBtn.lbl:SetWidth(230)
            local sel = (selectedRow and selectedRow.key == r.key)
            rowBtn.bg:SetColorTexture(sel and 0.32 or 0.11, sel and 0.25 or 0.10, sel and 0.12 or 0.08, 0.9)
            local badge = ""
            if r.total >= 4 then badge = string.format("|cff33ff66[%dв1]|r ", r.total)
            elseif r.total == 3 then badge = "|cff66ccff[3в1]|r " end
            local warnTag = r.stop.warn and "|cffff6644[Опасно] |r" or ""
            rowBtn.lbl:SetText(string.format("%s%s|cffffffff%s|r (%.0f, %.0f)", badge, warnTag, r.stop.nn, r.stop.x * 100, r.stop.y * 100))
            rowBtn.sub:SetText(string.format("Ост: %d (+%d реп.)  •  Собрано: %d/%d", r.rem, r.repRem, r.ready, r.rem))
            rowBtn:SetScript("OnClick", function() state.selectedStopKey = r.key saveNavState() refreshUI() end)
            y = y + 40
        end
        rowBtn:Show()
    end
    mainFrame.leftChild:SetHeight(math.max(10, y))

    for _, r in pairs(mainFrame.detRows) do if r then r:Hide() end end

    if not selectedRow then
        if mainFrame.btnSkipStop then mainFrame.btnSkipStop:Hide() end
        mainFrame.detTitle:SetText("|cff66ff66На этом этапе нет оставшихся заданий!|r")
        mainFrame.detTravel:SetText("Перейдите к следующему этапу сверху или нажмите «След. несданная ->».")
        mainFrame.detChild:SetHeight(10)
        return
    end

    if selectedRow.kind == "intro" then
        if mainFrame.btnSkipStop then mainFrame.btnSkipStop:Hide() end
        local intro = selectedRow.intro
        mainFrame.detTitle:SetText(string.format("|cffffd100%s|r", intro.name))
        mainFrame.detTravel:SetText(string.format(
            "|cff66ccffКак добраться:|r Выйдите из Оргриммара на юг в Степи -> Перекрёсток -> сразу у западных ворот лагерь снабжения (Докими: |cff66ff6649.6, 29.4|r).\n\n|cffffffff%s|r",
            intro.desc))
        mainFrame.detChild:SetHeight(10)
        return
    end

    if mainFrame.btnSkipStop then mainFrame.btnSkipStop:Show() end
    local zone = selectedRow.zone
    local stop = selectedRow.stop
    mainFrame.detTitle:SetText(string.format("|cffffd100%s|r — %s (%.1f, %.1f)", zone.name, stop.nn, stop.x * 100, stop.y * 100))
    mainFrame.detTravel:SetText(string.format("|cff66ccffЛокальный путь:|r %s", zone.travel))

    local dy = 0
    local detIdx = 0
    for i = 1, #(stop.q or {}) do
        local qid = stop.q[i]
        local w = ns.WRITS[qid]
        if w and not U.IsSkipped(qid) then
            detIdx = detIdx + 1
            local card = mainFrame.detRows[detIdx]
            if not card then
                card = CreateFrame("Frame", nil, mainFrame.detChild)
                card:SetWidth(404)
                card:SetHeight(58)
                card.bg = card:CreateTexture(nil, "BACKGROUND")
                card.bg:SetAllPoints()
                card.btnStar = U.CreateGoldButton(card, 24, 22, "*")
                card.btnStar:SetPoint("TOPRIGHT", -4, -4)
                card.btnSkip = U.CreateGoldButton(card, 44, 22, "Скип")
                card.btnSkip:SetPoint("TOPRIGHT", -32, -4)
                card.line1 = card:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
                card.line1:SetPoint("TOPLEFT", 6, -5)
                card.line1:SetWidth(322)
                card.line1:SetJustifyH("LEFT")
                U.SetSingleLine(card.line1)
                card.line2 = card:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
                card.line2:SetPoint("TOPLEFT", 6, -22)
                card.line2:SetWidth(392)
                card.line2:SetJustifyH("LEFT")
                U.SetSingleLine(card.line2)
                card.line3 = card:CreateFontString(nil, "OVERLAY", "GameFontHighlightSmall")
                card.line3:SetPoint("TOPLEFT", 6, -38)
                card.line3:SetWidth(392)
                card.line3:SetJustifyH("LEFT")
                U.SetSingleLine(card.line3)
                mainFrame.detRows[detIdx] = card
            end
            card:ClearAllPoints()
            card:SetPoint("TOPLEFT", 0, -dy)

            local done = U.IsQuestCompleted(qid)
            local inLog = U.IsQuestInLog(qid)
            local writHave = U.GetItemCount(w.w)
            local itemHave = U.GetItemCount(w.item)
            local needQty = w.qty or 1
            local planned = U.IsPlanned(qid)
            local est = (ns.Auction and ns.Auction.GetBundleEstimate) and ns.Auction.GetBundleEstimate(w) or nil
            local estStr = (ns.Auction and ns.Auction.FormatCoins) and ns.Auction.FormatCoins(est) or "?"
            local c100 = (ns.Auction and ns.Auction.GetCostPer100Rep) and ns.Auction.GetCostPer100Rep(w) or nil
            local c100Str = (c100 and ns.Auction and ns.Auction.FormatCoins) and (" (" .. ns.Auction.FormatCoins(c100) .. "/100р)") or ""

            card.bg:SetColorTexture(done and 0.08 or 0.13, done and 0.14 or 0.11, 0.09, 0.85)
            card.btnStar:SetText(planned and "|cffffd100*|r" or "|cff888888+|r")
            card.btnStar:SetScript("OnClick", function() U.TogglePlanned(qid) U.RefreshAll() end)
            card.btnSkip:SetScript("OnClick", function()
                U.SetSkipped(qid, true, "Маршрут")
                local _, curRem = getStopMetrics(stop)
                if curRem == 0 then
                    selectNextIncompleteAndPin(true)
                end
                U.RefreshAll()
            end)

            local statusStr = done and "|cff66ff66[Сдан]|r" or (inLog and "|cff66ccff[В журнале]|r" or "|cffffcc44[Доступен]|r")
            card.line1:SetText(string.format("Ранг %d (+%d реп.)  %s  •  АХ: %s%s", w.r, w.rep, statusStr, estStr, c100Str))

            local writColor = (writHave >= 1) and "|cff66ff66[В сумке: 1]|r" or "|cffff6666[Нет свитка]|r"
            local shortWrit = U.GetItemName(w.w):gsub("^[^:]+:%s*", "")
            card.line2:SetText(string.format("Свиток: %s %s", shortWrit, writColor))

            local itemColor = (itemHave >= needQty) and string.format("|cff66ff66[Есть %d/%d]|r", itemHave, needQty)
                or string.format("|cffffbb33[Нужно %d шт., есть %d]|r", needQty, itemHave)
            card.line3:SetText(string.format("Сдать: %s %s", U.GetItemName(w.item), itemColor))

            card:Show()
            dy = dy + 62
        end
    end
    mainFrame.detChild:SetHeight(math.max(10, dy))
end

function OrgrimmarWritRoute_Toggle()
    buildMainUI()
    if mainFrame:IsShown() then
        mainFrame:Hide()
    else
        mainFrame:Show()
        refreshUI()
    end
end

local function createMinimapButton()
    if not Minimap then return end
    local btn = CreateFrame("Button", "OrgrimmarWritRouteMinimapButton", Minimap)
    btn:SetSize(31, 31)
    btn:SetFrameStrata("MEDIUM")
    btn:SetFrameLevel(8)
    btn:SetHighlightTexture("Interface\\Minimap\\UI-Minimap-ZoomButton-Highlight")

    local bg = btn:CreateTexture(nil, "BACKGROUND")
    bg:SetTexture("Interface\\Minimap\\UI-Minimap-Background")
    bg:SetSize(25, 25)
    bg:SetPoint("CENTER")

    local icon = btn:CreateTexture(nil, "ARTWORK")
    icon:SetTexture("Interface\\ICONS\\INV_Misc_Note_02")
    icon:SetSize(19, 19)
    icon:SetPoint("CENTER")

    local border = btn:CreateTexture(nil, "OVERLAY")
    border:SetTexture("Interface\\Minimap\\MiniMap-TrackingBorder")
    border:SetSize(53, 53)
    border:SetPoint("TOPLEFT")

    local function updatePos()
        local ang = math.rad(OrgrimmarWritRouteDB.minimapAngle or 215)
        btn:ClearAllPoints()
        btn:SetPoint("CENTER", Minimap, "CENTER", math.cos(ang) * 80, math.sin(ang) * 80)
    end
    updatePos()

    btn:RegisterForClicks("LeftButtonUp", "RightButtonUp")
    btn:RegisterForDrag("LeftButton")
    btn:SetScript("OnDragStart", function(self)
        self:SetScript("OnUpdate", function()
            local mx, my = Minimap:GetCenter()
            local cx, cy = GetCursorPosition()
            local scale = Minimap:GetEffectiveScale()
            OrgrimmarWritRouteDB.minimapAngle = math.deg(math.atan2(cy / scale - my, cx / scale - mx))
            updatePos()
        end)
    end)
    btn:SetScript("OnDragStop", function(self) self:SetScript("OnUpdate", nil) end)
    btn:SetScript("OnClick", function(_, button)
        if button == "RightButton" then
            buildMainUI()
            mainFrame:Show()
            selectNextIncompleteAndPin(false)
        else
            OrgrimmarWritRoute_Toggle()
        end
    end)
    btn:SetScript("OnEnter", function(self)
        GameTooltip:SetOwner(self, "ANCHOR_LEFT")
        GameTooltip:AddLine("Маршрут и Планировщик торговцев", 1, 0.82, 0)
        GameTooltip:AddLine("ЛКМ: открыть маршрут / планировщик / ящики", 1, 1, 1)
        GameTooltip:AddLine("ПКМ: метка на следующую несданную точку", 0.5, 1, 0.5)
        GameTooltip:AddLine("/маршрут • /маршрут план • /маршрут ах • /маршрут ящики", 0.7, 0.7, 0.7)
        GameTooltip:Show()
    end)
    btn:SetScript("OnLeave", function() GameTooltip:Hide() end)
end

SLASH_ORGRIMMARWRITROUTE1 = "/wroute"
SLASH_ORGRIMMARWRITROUTE2 = "/writroute"
SLASH_ORGRIMMARWRITROUTE3 = "/маршрут"
SlashCmdList.ORGRIMMARWRITROUTE = function(msg)
    local cmd = (msg or ""):lower():match("^%s*(%S*)")
    if cmd == "next" or cmd == "след" then
        buildMainUI()
        mainFrame:Show()
        selectNextIncompleteAndPin(false)
    elseif cmd == "plan" or cmd == "план" then
        buildMainUI()
        state.mode = "PLANNER"
        mainFrame:Show()
        refreshUI()
    elseif cmd == "crates" or cmd == "ящики" then
        buildMainUI()
        state.mode = "CRATES"
        mainFrame:Show()
        refreshUI()
    elseif cmd == "skip" or cmd == "пропущено" then
        buildMainUI()
        state.mode = "SKIPPED"
        mainFrame:Show()
        refreshUI()
    elseif cmd == "map" or cmd == "карта" then
        state.showMapThread = not state.showMapThread
        OrgrimmarWritRouteDB.showMapThread = state.showMapThread
        updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey)
        print("|cffffd100Нить маршрута на карте:|r " .. (state.showMapThread and "ВКЛ" or "ВЫКЛ"))
    elseif cmd == "hud" or cmd == "худ" then
        if ns.Hud and ns.Hud.Toggle then ns.Hud.Toggle() end
    elseif cmd == "reset" or cmd == "сброс" then
        if ns.Hud and ns.Hud.ResetPosition then
            ns.Hud.ResetPosition()
            ns.Hud.SetVisible(true)
        end
        print("|cffffd100Позиция мини-окна сброшена под миникарту.|r")
    elseif cmd == "ah" or cmd == "ах" then
        if ns.Auction and ns.Auction.Show then ns.Auction.Show() end
    elseif cmd == "pack" or cmd == "сборка" then
        if ns.CratePacker and ns.CratePacker.CreateOrPickupMacro then
            ns.CratePacker.CreateOrPickupMacro()
        end
    elseif cmd == "shop" or cmd == "список" then
        showShoppingWindow(true)
    else
        OrgrimmarWritRoute_Toggle()
    end
end

local ev = CreateFrame("Frame")
local pendingRefresh = false
local function scheduleRefresh()
    if pendingRefresh then return end
    pendingRefresh = true
    if C_Timer and C_Timer.After then
        C_Timer.After(0.25, function()
            pendingRefresh = false
            U.RefreshAll()
            if shopFrame and shopFrame:IsShown() and shopFrame.editBox then
                shopFrame.editBox:SetText(buildShoppingText(shopFrame.allSafe))
            end
        end)
    else
        pendingRefresh = false
        U.RefreshAll()
    end
end

for _, e in ipairs({
    "PLAYER_LOGIN", "QUEST_TURNED_IN", "QUEST_ACCEPTED",
    "BAG_UPDATE_DELAYED", "MAIL_CLOSED", "UPDATE_FACTION",
    "PLAYER_LEVEL_UP", "GET_ITEM_INFO_RECEIVED",
    "TAXIMAP_OPENED", "ZONE_CHANGED_NEW_AREA"
}) do
    pcall(ev.RegisterEvent, ev, e)
end

local function stopContainsQuest(stopKey, qid)
    local stId, zi, si = tostring(stopKey or ""):match("^(%d+)_(%d+)_(%d+)$")
    stId, zi, si = tonumber(stId), tonumber(zi), tonumber(si)
    if not stId or not zi or not si then return false, false end
    for i = 1, #(ns.ROUTE_STAGES or {}) do
        local st = ns.ROUTE_STAGES[i]
        if st.id == stId then
            local z = st.zones and st.zones[zi]
            local stop = z and z.stops and z.stops[si]
            if not stop then return false, false end
            local contains = false
            for qi = 1, #(stop.q or {}) do
                if stop.q[qi] == qid then contains = true break end
            end
            if not contains then return false, false end
            local _, rem = getStopMetrics(stop)
            return true, (rem == 0)
        end
    end
    return false, false
end

ev:SetScript("OnEvent", function(_, event, arg1)
    if event == "PLAYER_LOGIN" then
        initDB()
        createMinimapButton()
        if ns.AutoTurnIn and ns.AutoTurnIn.Init then ns.AutoTurnIn.Init() end
        if ns.CratePacker and ns.CratePacker.Init then ns.CratePacker.Init() end
        if ns.Auction and ns.Auction.Init then ns.Auction.Init() end
        if ns.Hud and ns.Hud.Init then ns.Hud.Init() end
        updateWorldMapThreadFromStage(state.stageId, state.selectedStopKey)
        return
    elseif event == "TAXIMAP_OPENED" then
        recordOpenedTaxiNodes()
        return
    elseif event == "BAG_UPDATE_DELAYED" or event == "MAIL_CLOSED" then
        U.ReconcilePendingMailWithBags()
    elseif event == "QUEST_TURNED_IN" then
        local qid = tonumber(arg1)
        if qid and ns.WRITS and ns.WRITS[qid] then
            if state.mode == "ROUTE" and state.selectedStopKey then
                local belongs, stopDone = stopContainsQuest(state.selectedStopKey, qid)
                if belongs and stopDone then
                    selectNextIncompleteAndPin(true)
                    return
                end
            end
        end
    end
    scheduleRefresh()
end)

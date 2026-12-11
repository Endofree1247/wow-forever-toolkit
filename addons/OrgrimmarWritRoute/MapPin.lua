-- OrgrimmarWritRoute: MapPin.lua (метки на карте + нить маршрута: текущая линия ЖИРНАЯ, остальные ТОНКИЕ)
local _, ns = ...
local M = {}
ns.MapPin = M

local currentPin
local routeStops = {}
local routeActiveIdx = 0
local routeEnabled = true

local overlayFrame
local linePool = {}
local nodePool = {}
local hookedWorldMap = false

local function safeCall(fn, ...)
    if type(fn) ~= "function" then return nil end
    local ok, a, b, c, d = pcall(fn, ...)
    if ok then return a, b, c, d end
    return nil
end

local function isSecret(v)
    return issecretvalue and issecretvalue(v) or false
end

local function getOpenMap()
    local om = _G.OpenMap
    local wm = om and om.GetModule and safeCall(om.GetModule, om, "worldmap")
    return wm, _G.OpenMapAPI
end

local function isStitched()
    local _, api = getOpenMap()
    return api and api.IsStitched and safeCall(api.IsStitched) or false
end

local function getCanvas()
    local wmf = _G.WorldMapFrame
    if not wmf then return nil end
    local c = (wmf.GetCanvas and safeCall(wmf.GetCanvas, wmf)) or (wmf.ScrollContainer and wmf.ScrollContainer.Child)
    return c, wmf
end

-- Проекция координат (mapID, x, y) на текущую открытую карту мира (зона / континент / OpenMap)
local function projectPoint(mapID, x, y)
    if not mapID or mapID <= 0 or not x or not y then return nil end
    local _, wmf = getCanvas()
    if not wmf then return nil end
    local shown = safeCall(wmf.GetMapID, wmf)

    if isStitched() then
        local wm, api = getOpenMap()
        if api and api.WorldFromMap and wm and wm.HostMap and wm.FromWorld then
            local u, v = safeCall(api.WorldFromMap, mapID, x, y)
            local host = safeCall(wm.HostMap)
            if u and host and not isSecret(u) then
                local px, py = safeCall(wm.FromWorld, host, u, v)
                if px and py and not isSecret(px) then return px, py end
            end
        end
        return nil
    end

    if shown == mapID then return x, y end

    if C_Map and C_Map.GetMapRectOnMap and shown then
        local l, r, t, b = safeCall(C_Map.GetMapRectOnMap, mapID, shown)
        if l and r and t and b and not isSecret(l) and r > l and b > t then
            return l + (r - l) * x, t + (b - t) * y
        end
    end
    return nil
end

local function getPlayerProjectedPoint()
    if not (C_Map and C_Map.GetBestMapForUnit and C_Map.GetPlayerMapPosition) then return nil end
    local pMap = safeCall(C_Map.GetBestMapForUnit, "player")
    if not pMap or isSecret(pMap) or pMap <= 0 then return nil end
    local pos = safeCall(C_Map.GetPlayerMapPosition, pMap, "player")
    if not pos then return nil end
    local px, py
    if type(pos) == "table" and pos.GetXY then
        px, py = safeCall(pos.GetXY, pos)
    elseif type(pos) == "table" then
        px, py = pos.x, pos.y
    end
    if not px or not py or isSecret(px) or px <= 0 or py <= 0 then return nil end
    return projectPoint(pMap, px, py)
end

local function drawLineSegment(poolIdx, canvas, x1, y1, x2, y2, thickness, r, g, b, a)
    local line = linePool[poolIdx]
    if not line then
        line = overlayFrame:CreateLine(nil, "OVERLAY")
        linePool[poolIdx] = line
    end
    local cw = canvas:GetWidth() or 1
    local ch = canvas:GetHeight() or 1
    line:ClearAllPoints()
    line:SetStartPoint("TOPLEFT", canvas, "TOPLEFT", cw * x1, -(ch * y1))
    line:SetEndPoint("TOPLEFT", canvas, "TOPLEFT", cw * x2, -(ch * y2))
    if line.SetThickness then line:SetThickness(thickness) end
    line:SetColorTexture(r, g, b, a)
    line:Show()
    return poolIdx + 1
end

local function refreshOverlay()
    local canvas, wmf = getCanvas()
    if not canvas or not wmf or not wmf:IsShown() then
        if overlayFrame then overlayFrame:Hide() end
        return
    end
    if not routeEnabled or #routeStops == 0 then
        if overlayFrame then overlayFrame:Hide() end
        return
    end

    if not overlayFrame then
        overlayFrame = CreateFrame("Frame", nil, canvas)
        overlayFrame:SetAllPoints(canvas)
        local accum = 0
        overlayFrame:SetScript("OnUpdate", function(_, el)
            accum = accum + (el or 0)
            if accum >= 0.35 then
                accum = 0
                if routeEnabled and wmf:IsShown() and routeActiveIdx > 0 then
                    refreshOverlay()
                end
            end
        end)
    elseif overlayFrame:GetParent() ~= canvas then
        overlayFrame:SetParent(canvas)
        overlayFrame:SetAllPoints(canvas)
    end

    local _, api = getOpenMap()
    local top = api and api.ArtTopLevel and safeCall(api.ArtTopLevel)
    overlayFrame:SetFrameLevel(math.max((top or 0) + 18, (canvas:GetFrameLevel() or 1) + 1800))
    overlayFrame:Show()

    local scale = math.max(0.08, (wmf.GetCanvasScale and safeCall(wmf.GetCanvasScale, wmf)) or 1)
    local cw = canvas:GetWidth() or 1
    local ch = canvas:GetHeight() or 1

    for _, l in pairs(linePool) do if l then l:Hide() end end
    for _, n in pairs(nodePool) do if n then n:Hide() end end

    -- Проецируем все точки маршрута
    local projected = {}
    for i = 1, #routeStops do
        local st = routeStops[i]
        local px, py = projectPoint(st.m, st.x, st.y)
        projected[i] = (px and py) and { x = px, y = py, st = st, idx = i } or nil
    end

    local lineIdx = 1
    local thinPx = 2.0 / scale
    local thickOutlinePx = 9.0 / scale
    local thickCorePx = 5.5 / scale

    -- 1. Обычные (НЕ текущие) отрезки — ТОНКАЯ линия
    local prevProj = nil
    for i = 1, #routeStops do
        local p = projected[i]
        if p then
            if prevProj and i ~= routeActiveIdx then
                lineIdx = drawLineSegment(lineIdx, canvas, prevProj.x, prevProj.y, p.x, p.y, thinPx, 1.0, 0.80, 0.25, 0.55)
            elseif prevProj and i == routeActiveIdx then
                -- Если есть предыдущая точка, а игрок далеко или на другой карте, рисуем тонкую только если игрок рисует свою;
                -- ниже нарисуем ЖИРНУЮ текущую линию
            end
            prevProj = p
        end
    end

    -- 2. Текущий активный отрезок -> ЖИРНАЯ яркая линия (от позиции игрока или предыдущей точки до активной цели)
    local activeP = projected[routeActiveIdx]
    if activeP then
        local srcX, srcY = getPlayerProjectedPoint()
        if not srcX or not srcY then
            for k = routeActiveIdx - 1, 1, -1 do
                if projected[k] then
                    srcX, srcY = projected[k].x, projected[k].y
                    break
                end
            end
        end
        if srcX and srcY then
            local distSq = (activeP.x - srcX) ^ 2 + (activeP.y - srcY) ^ 2
            if distSq > 0.00001 then
                lineIdx = drawLineSegment(lineIdx, canvas, srcX, srcY, activeP.x, activeP.y, thickOutlinePx, 0.04, 0.04, 0.04, 0.72)
                lineIdx = drawLineSegment(lineIdx, canvas, srcX, srcY, activeP.x, activeP.y, thickCorePx, 0.25, 1.0, 0.45, 0.96)
            end
        end
    end

    -- 3. Номерные узлы на карте (1, 2, 3...)
    local nodeIdx = 1
    for i = 1, #routeStops do
        local p = projected[i]
        if p then
            local node = nodePool[nodeIdx]
            if not node then
                node = CreateFrame("Button", nil, overlayFrame)
                node.bg = node:CreateTexture(nil, "BACKGROUND")
                node.bg:SetAllPoints()
                node.bg:SetTexture("Interface\\CHARACTERFRAME\\TempPortraitAlphaMask")
                node.ring = node:CreateTexture(nil, "ARTWORK")
                node.ring:SetPoint("CENTER")
                node.ring:SetTexture("Interface\\Minimap\\MiniMap-TrackingBorder")
                node.txt = node:CreateFontString(nil, "OVERLAY", "GameFontNormalSmall")
                node.txt:SetPoint("CENTER", 0, 0)
                node:SetScript("OnEnter", function(self)
                    if not self.stopData then return end
                    GameTooltip:SetOwner(self, "ANCHOR_RIGHT")
                    GameTooltip:AddLine(string.format("#%d • %s", self.stopIdx or 0, self.stopData.nn or "?"), 1, 0.82, 0)
                    GameTooltip:AddLine(string.format("Координаты: %.1f, %.1f", (self.stopData.x or 0) * 100, (self.stopData.y or 0) * 100), 1, 1, 1)
                    if (self.stopData.rem or 0) > 0 then
                        GameTooltip:AddLine(string.format("Осталось квестов: %d", self.stopData.rem), 0.35, 1, 0.45)
                    else
                        GameTooltip:AddLine("Все задания здесь сданы", 0.6, 0.6, 0.6)
                    end
                    GameTooltip:AddLine("ЛКМ: выбрать текущей точкой", 0.8, 0.8, 0.8)
                    GameTooltip:Show()
                end)
                node:SetScript("OnLeave", function() GameTooltip:Hide() end)
                node:SetScript("OnClick", function(self)
                    if self.stopData and ns.SelectStopByKey then
                        ns.SelectStopByKey(self.stopData.key, true)
                    end
                end)
                nodePool[nodeIdx] = node
            end
            nodeIdx = nodeIdx + 1

            local isAct = (i == routeActiveIdx)
            local isDone = (p.st.rem or 0) == 0
            local sz = isAct and 24 or (isDone and 14 or 18)

            node.stopData = p.st
            node.stopIdx = i
            node:SetSize(sz, sz)
            node:SetScale(1 / scale)
            node:ClearAllPoints()
            node:SetPoint("CENTER", canvas, "TOPLEFT", (cw * p.x) / node:GetScale(), -(ch * p.y) / node:GetScale())

            if isAct then
                node.bg:SetVertexColor(0.15, 0.85, 0.32, 0.95)
                node.ring:SetSize(sz + 14, sz + 14)
                node.ring:SetVertexColor(1.0, 0.85, 0.15, 1)
                node.txt:SetText("|cffffffff" .. tostring(i) .. "|r")
            elseif isDone then
                node.bg:SetVertexColor(0.25, 0.45, 0.28, 0.75)
                node.ring:SetSize(sz + 8, sz + 8)
                node.ring:SetVertexColor(0.5, 0.6, 0.5, 0.6)
                node.txt:SetText("|cff88aa88+|r")
            else
                node.bg:SetVertexColor(0.28, 0.22, 0.10, 0.92)
                node.ring:SetSize(sz + 10, sz + 10)
                node.ring:SetVertexColor(1.0, 0.72, 0.18, 0.9)
                node.txt:SetText("|cffffd100" .. tostring(i) .. "|r")
            end
            node:Show()
        end
    end
end

local function ensureHooks()
    if hookedWorldMap then return end
    local wmf = _G.WorldMapFrame
    if not wmf then return end
    hookedWorldMap = true
    if wmf.OnMapChanged then hooksecurefunc(wmf, "OnMapChanged", refreshOverlay) end
    if wmf.OnCanvasScaleChanged then hooksecurefunc(wmf, "OnCanvasScaleChanged", refreshOverlay) end
    wmf:HookScript("OnShow", function()
        if C_Timer and C_Timer.After then C_Timer.After(0, refreshOverlay) else refreshOverlay() end
    end)
    local _, api = getOpenMap()
    if api and api.RegisterCallback then
        pcall(api.RegisterCallback, M, "OpenMap_ViewChanged", refreshOverlay)
        pcall(api.RegisterCallback, M, "OpenMap_StitchedChanged", refreshOverlay)
    end
end

function M.SetRouteOverlay(stops, activeIndex, enabled)
    ensureHooks()
    routeStops = stops or {}
    routeActiveIdx = activeIndex or 0
    routeEnabled = (enabled ~= false)
    refreshOverlay()
end

function M.RefreshOverlay()
    ensureHooks()
    refreshOverlay()
end

local function openWorldMap(mapID, x, y)
    local _, wmf = getCanvas()
    if not wmf then return end
    if not wmf:IsShown() then
        if ToggleWorldMap then pcall(ToggleWorldMap)
        elseif ShowUIPanel then pcall(ShowUIPanel, wmf) end
    end
    local _, api = getOpenMap()
    if isStitched() and api and api.WorldFromMap and api.ShowWorld then
        local u, v = safeCall(api.WorldFromMap, mapID, x, y)
        if u and not isSecret(u) then
            pcall(api.ShowWorld, u, v)
            return
        end
    end
    if wmf.SetMapID and mapID and mapID > 0 then
        pcall(wmf.SetMapID, wmf, mapID)
    end
end

function M.Set(mapID, x, y, title)
    ensureHooks()
    if not mapID or mapID <= 0 or not x or not y then
        print("|cffffd100Маршрут торговцев:|r точные координаты отсутствуют — проверьте описание в журнале.")
        return false
    end

    currentPin = { mapID = mapID, x = x, y = y, title = title or "Точка маршрута" }

    local wm = getOpenMap()
    if wm and wm.TrackPoint then
        pcall(wm.TrackPoint, mapID, x, y, title or "Маршрут торговцев")
    elseif C_Map and C_Map.SetUserWaypoint and UiMapPoint and UiMapPoint.CreateFromCoordinates then
        local canSet = (not C_Map.CanSetUserWaypointOnMap) or safeCall(C_Map.CanSetUserWaypointOnMap, mapID)
        if canSet then
            local pt = safeCall(UiMapPoint.CreateFromCoordinates, mapID, x, y)
            if pt then
                pcall(C_Map.SetUserWaypoint, pt)
                if C_SuperTrack and C_SuperTrack.SetSuperTrackedUserWaypoint then
                    pcall(C_SuperTrack.SetSuperTrackedUserWaypoint, true)
                end
            end
        end
    end

    if TomTom and TomTom.AddWaypoint then
        pcall(TomTom.AddWaypoint, TomTom, mapID, x, y, {
            title = title or "Маршрут торговцев",
            persistent = false,
            from = "OrgrimmarWritRoute"
        })
    end

    openWorldMap(mapID, x, y)
    if C_Timer and C_Timer.After then C_Timer.After(0.05, refreshOverlay) else refreshOverlay() end

    local mapInfo = C_Map and C_Map.GetMapInfo and safeCall(C_Map.GetMapInfo, mapID)
    local zoneName = (type(mapInfo) == "table" and type(mapInfo.name) == "string") and mapInfo.name or ("Карта #" .. tostring(mapID))
    print(string.format("|cffffd100[Маршрут]|r %s — %s (|cff66ff66%.1f, %.1f|r)",
        tostring(title or "Цель"), zoneName, x * 100, y * 100))
    return true
end

function M.Current()
    return currentPin
end

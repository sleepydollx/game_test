local RunService = game:GetService("RunService")
local ReplicatedStorage = game:GetService("ReplicatedStorage")
local Players = game:GetService("Players")
local Debris = game:GetService("Debris")
local Templates = ReplicatedStorage:FindFirstChild("Templates")

local ENEMY_SPAWN_INTERVAL = 3.0
local COIN_SPAWN_INTERVAL = 5.0
local ENEMY_MIN_SPEED = 20
local ENEMY_MAX_SPEED = 40
local COIN_MIN_SPEED = 8
local COIN_MAX_SPEED = 18
local SPAWN_XZ_RANGE = 70
local SPAWN_Y = 80

local function randomRange(minv, maxv)
	return minv + math.random() * (maxv - minv)
end

local function onPlayerAdded(player)
	local leaderstats = Instance.new("Folder")
	leaderstats.Name = "leaderstats"
	leaderstats.Parent = player

	local score = Instance.new("IntValue")
	score.Name = "Score"
	score.Value = 0
	score.Parent = leaderstats

	local lives = Instance.new("IntValue")
	lives.Name = "Lives"
	lives.Value = 3
	lives.Parent = leaderstats
end
Players.PlayerAdded:Connect(onPlayerAdded)
for _, p in ipairs(Players:GetPlayers()) do
	if not p:FindFirstChild("leaderstats") then
		onPlayerAdded(p)
	end
end

-- Spawner utilities
local function spawnEnemy()
	if not Templates then return end
	local template = Templates:FindFirstChild("EnemyTemplate")
	if not template then return end

	local enemy = template:Clone()
	enemy.Name = "FallingEnemy"
	enemy.Parent = workspace

	local x = math.random(-SPAWN_XZ_RANGE, SPAWN_XZ_RANGE)
	local z = math.random(-SPAWN_XZ_RANGE, SPAWN_XZ_RANGE)
	if enemy:IsA("BasePart") then
		enemy.Position = Vector3.new(x, SPAWN_Y, z)
	elseif enemy.PrimaryPart then
		enemy:SetPrimaryPartCFrame(CFrame.new(x, SPAWN_Y, z))
	end

	enemy.CanCollide = true
	if enemy:IsA("BasePart") then enemy.Anchored = false end

	local speed = randomRange(ENEMY_MIN_SPEED, ENEMY_MAX_SPEED)
	local bv = Instance.new("BodyVelocity")
	bv.Velocity = Vector3.new(0, -speed, 0)
	bv.MaxForce = Vector3.new(0, 1e5, 0)
	bv.Parent = (enemy.PrimaryPart or enemy)

	Debris:AddItem(enemy, 30)

	local touchedConn
	touchedConn = enemy.Touched:Connect(function(part)
		local char = part:FindFirstAncestorOfClass("Model")
		if char and char:FindFirstChild("Humanoid") then
			local player = Players:GetPlayerFromCharacter(char)
			if player then
				local hum = char:FindFirstChild("Humanoid")
				if hum and hum.Health > 0 then
					hum:TakeDamage(50)
				end
				local s = player:FindFirstChild("leaderstats") and player.leaderstats:FindFirstChild("Score")
				if s then
					s.Value = math.max(0, s.Value - 10)
				end
			end
			if touchedConn then touchedConn:Disconnect() end
			if enemy and enemy.Parent then enemy:Destroy() end
		end
	end)
end

local function spawnCoin()
	if not Templates then return end
	local template = Templates:FindFirstChild("CoinTemplate")
	if not template then return end

	local coin = template:Clone()
	coin.Name = "FallingCoin"
	coin.Parent = workspace

	local x = math.random(-SPAWN_XZ_RANGE, SPAWN_XZ_RANGE)
	local z = math.random(-SPAWN_XZ_RANGE, SPAWN_XZ_RANGE)
	if coin:IsA("BasePart") then
		coin.Position = Vector3.new(x, SPAWN_Y, z)
	elseif coin.PrimaryPart then
		coin:SetPrimaryPartCFrame(CFrame.new(x, SPAWN_Y, z))
	end

	coin.CanCollide = false
	if coin:IsA("BasePart") then coin.Anchored = false end

	local speed = randomRange(COIN_MIN_SPEED, COIN_MAX_SPEED)
	local bv = Instance.new("BodyVelocity")
	bv.Velocity = Vector3.new(0, -speed, 0)
	bv.MaxForce = Vector3.new(0, 1e5, 0)
	bv.Parent = (coin.PrimaryPart or coin)

	Debris:AddItem(coin, 20)

	local touchedConn
	touchedConn = coin.Touched:Connect(function(part)
		local char = part:FindFirstAncestorOfClass("Model")
		if char and char:FindFirstChild("Humanoid") then
			local player = Players:GetPlayerFromCharacter(char)
			if player then
				local s = player:FindFirstChild("leaderstats") and player.leaderstats:FindFirstChild("Score")
				if s then
					s.Value = s.Value + 5
				end
				local sound = coin:FindFirstChild("CollectSound")
				if sound then pcall(function() sound:Play() end) end
				local particles = coin:FindFirstChild("Particles")
				if particles and particles.Emit then pcall(function() particles:Emit(10) end) end
			end
			if touchedConn then touchedConn:Disconnect() end
			if coin and coin.Parent then coin:Destroy() end
		end
	end)
end

-- Spawn loops
task.spawn(function()
	while true do
		spawnEnemy()
		task.wait(ENEMY_SPAWN_INTERVAL)
	end
end)

task.spawn(function()
	while true do
		spawnCoin()
		task.wait(COIN_SPAWN_INTERVAL)
	end
end)
local PathfindingService = game:GetService("PathfindingService")
local Players = game:GetService("Players")

local npc = script.Parent
local humanoid = npc:WaitForChild("Humanoid")
local root = npc:WaitForChild("HumanoidRootPart")

local DETECTION_RADIUS = 40
local ATTACK_DISTANCE = 4
local DAMAGE = 20
local ATTACK_COOLDOWN = 1.5

local attacking = false

local function getNearestPlayer()
	local nearestCharacter = nil
	local shortestDistance = DETECTION_RADIUS

	for _, player in pairs(Players:GetPlayers()) do
		if player.Character and player.Character:FindFirstChild("HumanoidRootPart") then
			local distance = (player.Character.HumanoidRootPart.Position - root.Position).Magnitude
			if distance < shortestDistance then
				shortestDistance = distance
				nearestCharacter = player.Character
			end
		end
	end

	return nearestCharacter
end
local function createPath(destination)
	local path = PathfindingService:CreatePath({
		AgentRadius = 2,
		AgentHeight = 5,
		AgentCanJump = true,
		AgentJumpHeight = 8,
		AgentMaxSlope = 45
	})

	path:ComputeAsync(root.Position, destination)
	return path
end

local function followPath(path, targetHumanoid)
	for _, waypoint in pairs(path:GetWaypoints()) do
		if targetHumanoid.Health <= 0 then return end

		humanoid:MoveTo(waypoint.Position)
		humanoid.MoveToFinished:Wait()

		if waypoint.Action == Enum.PathWaypointAction.Jump then
			humanoid:ChangeState(Enum.HumanoidStateType.Jumping)
		end
	end
end

while true do
	local targetCharacter = getNearestPlayer()

	if targetCharacter then
		local targetHumanoid = targetCharacter:FindFirstChild("Humanoid")
		local targetRoot = targetCharacter:FindFirstChild("HumanoidRootPart")

		if targetHumanoid and targetHumanoid.Health > 0 then
			local distance = (targetRoot.Position - root.Position).Magnitude

			
			if distance <= ATTACK_DISTANCE and not attacking then
				attacking = true
				targetHumanoid:TakeDamage(DAMAGE)
				task.wait(ATTACK_COOLDOWN)
				attacking = false
			else
			
				local path = createPath(targetRoot.Position)

				if path.Status == Enum.PathStatus.Success then
					followPath(path, targetHumanoid)
				end
			end
		end
	end

	task.wait(0.5)
end
local PathfindingService = game:GetService("PathfindingService")
local Players = game:GetService("Players")

local npc = script.Parent
local humanoid = npc:WaitForChild("Humanoid")
local root = npc:WaitForChild("HumanoidRootPart")

local FOLLOW_DISTANCE = 8
local DETECTION_RADIUS = 35
local HEAL_AMOUNT = 15
local HEAL_COOLDOWN = 5

local healing = false

local function getNearestPlayer()
	local nearestChar = nil
	local shortest = DETECTION_RADIUS

	for _, player in pairs(Players:GetPlayers()) do
		if player.Character and player.Character:FindFirstChild("HumanoidRootPart") then
			local dist = (player.Character.HumanoidRootPart.Position - root.Position).Magnitude
			if dist < shortest then
				shortest = dist
				nearestChar = player.Character
			end
		end
	end

	return nearestChar
end

local function createPath(destination)
	local path = PathfindingService:CreatePath({
		AgentRadius = 2,
		AgentHeight = 5,
		AgentCanJump = true,
		AgentJumpHeight = 8,
		AgentMaxSlope = 45
	})

	path:ComputeAsync(root.Position, destination)
	return path
end

local function follow(character)
	local targetRoot = character:FindFirstChild("HumanoidRootPart")
	local targetHumanoid = character:FindFirstChild("Humanoid")
	if not targetRoot or not targetHumanoid then return end

	local distance = (targetRoot.Position - root.Position).Magnitude

	if distance <= FOLLOW_DISTANCE and targetHumanoid.Health < targetHumanoid.MaxHealth and not healing then
		healing = true
		targetHumanoid.Health = math.min(
			targetHumanoid.Health + HEAL_AMOUNT,
			targetHumanoid.MaxHealth
		)
		print("Jax:Let There Be Light")
		task.wait(HEAL_COOLDOWN)
		healing = false
	end

	if distance > FOLLOW_DISTANCE then
		local path = createPath(targetRoot.Position)
		if path.Status == Enum.PathStatus.Success then
			for _, waypoint in pairs(path:GetWaypoints()) do
				humanoid:MoveTo(waypoint.Position)
				humanoid.MoveToFinished:Wait()

				if waypoint.Action == Enum.PathWaypointAction.Jump then
					humanoid:ChangeState(Enum.HumanoidStateType.Jumping)
				end
			end
		end
	end
end

while true do
	local target = getNearestPlayer()
	if target then
		follow(target)
	end
	task.wait(0.5)
end
local PathfindingService = game:GetService("PathfindingService")
local Players = game:GetService("Players")

local pet = script.Parent
local humanoid = pet:WaitForChild("Humanoid")
local root = pet:WaitForChild("HumanoidRootPart")
local FOLLOW_DISTANCE = 6
local TELEPORT_DISTANCE = 40
local DETECTION_RADIUS = 60

local owner = nil

local function findOwner()
	for _, player in pairs(Players:GetPlayers()) do
		if player.Character and player.Character:FindFirstChild("HumanoidRootPart") then
			owner = player
			break
		end
	end
end

findOwner()

local function createPath(destination)
	local path = PathfindingService:CreatePath({
		AgentRadius = 2,
		AgentHeight = 4,
		AgentCanJump = true,
		AgentJumpHeight = 8,
		AgentMaxSlope = 45
	})

	path:ComputeAsync(root.Position, destination)
	return path
end

local function followOwner()
	if not owner or not owner.Character then return end

	local ownerRoot = owner.Character:FindFirstChild("HumanoidRootPart")
	if not ownerRoot then return end

	local distance = (ownerRoot.Position - root.Position).Magnitude

	if distance > TELEPORT_DISTANCE then
		root.CFrame = ownerRoot.CFrame * CFrame.new(2, 0, -2)
		return
	end

	if distance <= FOLLOW_DISTANCE then
		humanoid:MoveTo(root.Position)
		return
	end

	local path = createPath(ownerRoot.Position)
	if path.Status == Enum.PathStatus.Success then
		for _, waypoint in pairs(path:GetWaypoints()) do
			humanoid:MoveTo(waypoint.Position)
			humanoid.MoveToFinished:Wait()

			if waypoint.Action == Enum.PathWaypointAction.Jump then
				humanoid:ChangeState(Enum.HumanoidStateType.Jumping)
			end
		end
	end
end

while true do
	followOwner()
	task.wait(0.4)
end
local pet = script.Parent
local humanoid = pet:WaitForChild("Humanoid")
local root = pet:WaitForChild("HumanoidRootPart")

local clickDetector = pet:FindFirstChild("ClickDetector")
if not clickDetector then
	clickDetector = Instance.new("ClickDetector")
	clickDetector.Parent = pet
end

local sitting = false

local function sit()
	sitting = true
	humanoid:MoveTo(root.Position)
	humanoid.Sit = true
	print("Sit!")
end


local function stand()
	sitting = false
	humanoid.Sit = false
	print("Follow1")
end

clickDetector.MouseClick:Connect(function(player)
	if sitting then
		stand()
	else
		sit()
	end
end) 
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local DialogueEvent = ReplicatedStorage:WaitForChild("DialogueEvent")

local Dialogues = {
    Intro = {
        {speaker = "Jax", text = "Let there be light."},
        {speaker = "Luna", text = "Be careful with that power."}
    }
}

local function startDialogue(player, dialogueName)
    local sequence = Dialogues[dialogueName]

    for _, line in ipairs(sequence) do
        DialogueEvent:FireClient(player, line.speaker, line.text)
        task.wait(waitTime) 
    end
end

Players.PlayerAdded:Connect(function(player)
    task.wait(2)

    local character = player.Character
    print(character.Name)

    startDialogue(player, "Intro) 
end) 
Local npc = script.Parent 
Local humanoid = npc:WaitForChild("Humanoid")
Local root = npc:WaitForChild("HumanoidRootPart") 
Local DETECTION_RADIUS = 30
Local ATTACK_DISTANCE = 4
Local DAMAGE = 20 
--// Services
local Players = game:GetService("Players")
local PathfindingService = game:GetService("PathfindingService")

--// NPC CONFIG
local NPC = script.Parent
local NPC_Humanoid = NPC:WaitForChild("Humanoid")
local NPC_HRP = NPC:WaitForChild("HumanoidRootPart")

local ATTACK_DAMAGE = 15
local ATTACK_RANGE = 5       -- jarak serang
local FOLLOW_DISTANCE = 30   -- jarak ngejar player
local ATTACK_COOLDOWN = 2
local SPEED = 16

local attacking = false

--// Helper: Deal damage
local function attackPlayer(player)
    if attacking then return end
    local character = player.Character
    if not character then return end
    local humanoid = character:FindFirstChild("Humanoid")
    if not humanoid then return end

    attacking = true
    humanoid:TakeDamage(ATTACK_DAMAGE)
    task.wait(ATTACK_COOLDOWN)
    attacking = false
end

--// Helper: Chase nearest player
local function chasePlayer(player)
    local character = player.Character
    if not character then return end
    local targetHRP = character:FindFirstChild("HumanoidRootPart")
    if not targetHRP then return end

    while player.Parent and NPC_HRP.Parent do
        local distance = (NPC_HRP.Position - targetHRP.Position).Magnitude

        if distance <= ATTACK_RANGE then
            attackPlayer(player)
        elseif distance <= FOLLOW_DISTANCE then
            -- Pathfinding
            local path = PathfindingService:CreatePath({
                AgentRadius = 2,
                AgentHeight = 5,
                AgentCanJump = true,
                AgentJumpHeight = 10
            })
            path:ComputeAsync(NPC_HRP.Position, targetHRP.Position)
            path:MoveTo(NPC_HRP)
            path.TraverserFinished:Wait()
        end

        task.wait(0.5)
    end
end

--// Main Loop
task.spawn(function()
    while true do
        local nearestPlayer
        local shortestDistance = math.huge

        for _, player in pairs(Players:GetPlayers()) do
            local char = player.Character
            if char and char:FindFirstChild("HumanoidRootPart") then
                local dist = (NPC_HRP.Position - char.HumanoidRootPart.Position).Magnitude
                if dist < shortestDistance then
                    shortestDistance = dist
                    nearestPlayer = player
                end
            end
        end

        if nearestPlayer then
            chasePlayer(nearestPlayer)
        end

        task.wait(1)
    end
end)

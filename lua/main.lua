local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local DialogueEvent = ReplicatedStorage:WaitForChild("DialogueEvent")

local Dialogues = {
    Intro = {
        {speaker = "Jax", text = "Let there be light."},
        {speaker = "Luna", text = "Be careful with that power."},
        {speaker = "Jax", text = "Relax. I know what I'm doing."}
    }
}

local function startDialogue(player, dialogueName)
    local sequence = Dialogues[dialogueName]

    for i = 1, #sequence do
        local line = sequence[i]

        DialogueEvent:FireClient(player, line.speaker)

        task.wait(delayTime)
    end
end

Players.PlayerAdded:Connect(function(player)

    task.wait(1)

    print(player.Character.Name)

    startDialogue(player, "Introo")

end)
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local DialogueEvent = ReplicatedStorage:WaitForChild("DialogueEvent")

local Dialogues = {
    Intro = {
        {speaker = "Jax", text = "Let there be light."},
        {speaker = "Luna", text = "You shouldn't use that power so recklessly."},
        {speaker = "Jax", text = "Relax. I know what I'm doing."}
    }
}

local function startDialogue(player, dialogueName)

    local sequence = Dialogues[dialogueName]

    if sequence == nil then
        warn("Dialogue not found: " .. dialogueName)
    end

    for _, line in pairs(sequence) do

        DialogueEvent:FireClient(player, line.speaker, line.text)

        task.wait(waitTime)

    end

end

Players.PlayerAdded:Connect(function(player)

    task.wait(1)

    local character = player.Character
    local humanoid = character:FindFirstChild("Humanoid")

    if humanoid.Health < 100 then
        startDialogue(player, "Intro")
    end

end)
local Players = game:GetService("Players"

local function startDialogue(player)
    print("Start dialog"
end
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local DialogueEvent = ReplicatedStorage:WaitForChild("DialogueEvent")

local Dialogues = {
    Intro = {
        {speaker = "Jax", text = "Let there be light."},
        {speaker = "Luna", text = "You shouldn't use that power so recklessly."},
        {speaker = "Jax", text = "Relax. I know what I'm doing."}
    }
}

local defaultDelay = 2

local function startDialogue(player: Player, dialogueName: string)

    local sequence = Dialogues[dialogueName]

    if not sequence then
        warn("Dialogue not found: " .. dialogueName)
    end

    for index, line in ipairs(sequence) do

        local speaker: string = line.speaker
        local text: string = line.Text

        DialogueEvent:FireClient(player, speaker, text)

        task.wait(defaultdelay)

    end

end
--// Services
local Players = game:GetService("Players")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

--// RemoteEvent
local DialogueEvent = ReplicatedStorage:WaitForChild("DialogueEvent")

local Dialogues = {

    Intro = {
        {speaker = "Jax", text = "Let there be light."},
        {speaker = "Luna", text = "Be careful with that power."},
        {speaker = "Jax", text = "Relax. I know what I'm doing."}
    },

    Heal = {
        {speaker = "Jax", text = "Hold still."},
        {speaker = "Jax", text = "This won't hurt."}
    }

}

local DEFAULT_DELAY = 2

local function startDialogue(player: Player, dialogueName: string)

    local sequence = Dialogues[dialogueName]
    if not sequence then
        warn("Dialogue not found:", dialogueName)
        return
    end

    for _, line in ipairs(sequence) do

        if line.speaker and line.text then
            DialogueEvent:FireClient(player, line.speaker, line.text)
            task.wait(DEFAULT_DELAY)
        else
            warn("Invalid dialogue line detected")
        end

    end
end

Players.PlayerAdded:Connect(function(player)

    player.CharacterAdded:Connect(function(character)

        local humanoid = character:WaitForChild("Humanoid")

        -- Contoh trigger
        if humanoid.Health == humanoid.MaxHealth then
            startDialogue(player, "Intro")
        end

    end)

end)

return {
    StartDialogue = startDialogue
}


Players.PlayerAdded:Connect(function(player)

    local character = player.Character
    local humanoid = character:FindFirstChild("Humanoid")

    if humanoid then
        if humanoid.Health < 100 then
            startDialogue(player, "Intro")
        end
    end

end) 

local ReplicatedStorage = game:GetService("ReplicatedStorage")
local DialogueEvent = ReplicatedStorage:WaitForChild("DialogueEvent")

local gui = script.Parent
local frame = gui.Frame
local nameLabel = frame.NameLabel
local dialogueLabel = frame.DialogueLabel
local nextButton = frame.NextButton
local skipButton = frame.SkipButton

frame.Visible = false
nextButton.Visible = false
skipButton.Visible = false

local waitingForNext = false
local skipRequested = false

DialogueEvent.OnClientEvent:Connect(function(speaker, text)
    frame.Visible = true
    nextButton.Visible = false
    skipButton.Visible = true
    nameLabel.Text = speaker
    dialogueLabel.Text = ""
    waitingForNext = true
    skipRequested = false

    for i = 1, #text do
        if skipRequested then
            dialogueLabel.Text = text
            break
        end
        dialogueLabel.Text = string.sub(text, 1, i)
        task.wait(0.03)
    end

    nextButton.Visible = true

    while waitingForNext do
        nextButton.MouseButton1Click:Connect(function()
            waitingForNext = false
        end)
        skipButton.MouseButton1Click:Connect(function()
            waitingForNext = false
            skipRequested = true
        end)
        task.wait()
    end

if(Somethingother == true)
if(somethingotherother == true)

if(Something)
else if(SomethingOther)
else if (SomethingOterOther)

//
better:
int whatHappens = 0;

public void DoSomething(int what)
{
whatHappens = what;

switch(what)
{
case 0:

break;

case 1: 
Invoke("INVOKET_TheResult_1",0.1f); // ore your time.
break;
}


Feature: Stop Bugging Me - discovering an ancient danger doesn't stop play
  Spec 001 (specs/001-quiet-alert-pauses/), user story 1, the "several ancient dangers" and
  "forced normal speed" edge cases, and SC-001. Custom steps: contracts/test-steps.md.

  Every scenario loads a fresh copy of the test colony and starts with the mod as installed.
  The ancient danger is the game's own map trigger and letter action, so the message goes through
  the game's real letter path. No step calls TickManager.Pause() or anything of the mod's patches.

  The first scenario, with "US2.1" in other-alerts.feature, is what tasks T010 uses to prove in the
  running game that the pause patch isn't bypassed. Keep it first.

  Background:
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"
    And an undiscovered ancient danger is on the map

  @us1 @test-colony @timeout:180
  Scenario: US1.1 - at normal speed, the message arrives and the game keeps running
    Given the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 1
    And the game is not being forced to normal speed
    And no errors were logged

  @us1 @test-colony @timeout:180
  Scenario: US1.2 - at speed 3, the message arrives and the speed setting is still 3
    Given the game is running at speed 3
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 3
    And the game is not being forced to normal speed
    And no errors were logged

  @us1 @test-colony @timeout:180
  Scenario: US1.3 - the message keeps its title, text, colour, sound and place in the history
    Given the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the ancient danger message has the game's own title, text, colour and sound
    And the ancient danger message is in the message history
    And the game is still running at speed 1
    And no errors were logged

  # Opening any message pauses the game while its window is open. That is the game's own
  # behaviour and stays (edge case "Opening a message").
  @us1 @edge @test-colony @timeout:180
  Scenario: US1.4 - opening the message and jumping to the location works as before
    Given the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the game is still running at speed 1
    Given the camera is looking far away from the ancient danger
    When the player opens the ancient danger message
    Then the game is paused
    When the player chooses to jump to the location
    Then the view is at the ancient danger
    And the game is still running at speed 1
    And no errors were logged

  # The map trigger only checks while the game runs, so here the trigger's own signal is sent.
  @us1 @test-colony
  Scenario: US1.5 - a game that is paused stays paused
    Given the game is running at speed 2
    And the game is paused by the player
    When an ancient danger is discovered
    Then the ancient danger message has arrived
    And the game is paused
    When the player unpauses the game
    Then the game is still running at speed 2
    And no errors were logged

  @us1 @edge @test-colony @timeout:300
  Scenario: Edge - several ancient dangers one after another, none of them pauses
    Given 3 undiscovered ancient dangers are on the map
    And the game is running at speed 3
    Then colonists discover the ancient dangers one after another, and the game keeps running at speed 3 each time
    And 3 ancient danger messages have arrived
    And no errors were logged

  @us1 @sc-001 @slow @test-colony @timeout:600
  Scenario: SC-001 - 10 discoveries, 10 messages, 0 pauses
    Given 10 undiscovered ancient dangers are on the map
    And the game is running at speed 3
    Then colonists discover the ancient dangers one after another, and the game keeps running at speed 3 each time
    And 10 ancient danger messages have arrived
    And no errors were logged

  # The game's own short slow-down when enemies are close is not a pause. It stays, and the
  # player's speed setting is not changed by it.
  @us1 @edge @test-colony
  Scenario: Edge - a forced slow-down already running is left as it is
    Given the game is running at speed 3
    And the game is forcing normal speed because enemies are near
    When an ancient danger is discovered
    Then the ancient danger message has arrived
    And the game is still forcing normal speed
    And the game is still running at speed 3
    And no errors were logged

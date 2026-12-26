@us4 @isekai @requires:Poupun.IsekaiCreaturesAddon
Feature: Stop Bugging Me - an Isekai monster hunt doesn't pause when the creature notices you
  Spec 001, user story 4 (US4.5 is in options.feature and loads-cleanly.feature) and FR-009.
  Custom steps: contracts/test-steps.md.

  Needs Isekai RPG Leveling and Isekai Creatures. In the normal run, without them, Pickle reports
  every scenario here as skipped, not failed. In the Isekai test setup (tasks T021) run
  "-Filter @isekai", and the run must report 0 skipped: a skip there means the mod didn't load and
  nothing was tested.

  The messages are made from the other mod's own text keys and sent through the game's letter
  list. A real hunt from start to finish is a manual check.

  Background:
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"

  @test-colony
  Scenario: US4.1 - the "Engaged" message arrives with its sound and the game keeps its speed
    Then mod "JellyCreative.IsekaiLeveling" is loaded
    Given the game is running at speed 3
    When Isekai Creatures announces that the creature has noticed you
    Then the creature's message has arrived as the other mod wrote it, with its sound
    And the game is still running at speed 3
    And the game is not being forced to normal speed
    And no errors were logged

  @test-colony
  Scenario: US4.2 - switched on, the "Engaged" message pauses
    Given the player has switched the pause for "IsekaiHuntEngaged" on
    And the game is running at speed 1
    When Isekai Creatures announces that the creature has noticed you
    Then the creature's message has arrived as the other mod wrote it, with its sound
    And the game is paused
    And no errors were logged

  @test-colony
  Scenario: US4.3 - "Incoming" still pauses
    Given the game is running at speed 1
    When Isekai Creatures announces an incoming raid
    Then the other mod's incoming raid message has arrived
    And the game is paused
    And no errors were logged

  @test-colony
  Scenario: US4.3 - "Raid" still pauses
    Given the game is running at speed 1
    When Isekai Creatures announces a raid
    Then the other mod's raid message has arrived
    And the game is paused
    And no errors were logged

  Scenario: US4.4 - the options also list the monster hunt alert, switched off
    When the player opens the mod's options
    Then the options page lists 2 alerts
    And the options page lists "SBM_AncientDanger" first
    And the options page shows "SBM_AncientDanger" with a cross
    And the options page shows "SBM_IsekaiHuntEngaged" with a cross
    And no errors were logged

  # Each alert has its own switch.
  @edge @test-colony
  Scenario: FR-004 - switching the ancient danger on leaves the monster hunt quiet
    Given the player has switched the pause for "AncientDanger" on
    And the game is running at speed 1
    When Isekai Creatures announces that the creature has noticed you
    Then the creature's message has arrived as the other mod wrote it, with its sound
    And the game is still running at speed 1
    And no errors were logged

  # The title contains the quest's name, so only the text may identify the alert.
  @edge @test-colony
  Scenario: Edge - a message with an "Engaged" title and other text pauses
    Given the game is running at speed 1
    When a major threat message with an engaged title and different text arrives
    Then the unlisted threat message has arrived
    And the game is paused
    And no errors were logged

  @edge @test-colony @timeout:180
  Scenario: Edge - with Isekai loaded, ancient dangers are still quiet
    Given an undiscovered ancient danger is on the map
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 1
    And no errors were logged

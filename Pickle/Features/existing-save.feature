Feature: Stop Bugging Me - safe to add and to remove
  Spec 001, user story 5 scenarios 1 and 2, FR-013 and SC-005. US5.3 is in loads-cleanly.feature.
  Custom steps: contracts/test-steps.md.

  A scenario can't change the mod list, so "made without the mod" is a save with this mod taken out
  of the save's mod list, and "loaded without the mod" is checked only as far as the save holding
  nothing of the mod's. Actually removing the mod and loading is a manual check (quickstart.md).

  Background:
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"
    And an undiscovered ancient danger is on the map

  @us5 @test-colony @timeout:600
  Scenario: US5.1 - a save made without the mod, with an undiscovered ancient danger
    Given the test colony is saved as a save made without the mod, and loaded
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 1
    And no errors were logged

  @us5 @fr-013 @test-colony @timeout:600
  Scenario: US5.2 - a save made with the mod holds nothing of it beyond the mod list
    Given the player has switched the pause for "AncientDanger" on
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the game is paused
    And the game saved now holds nothing of Stop Bugging Me beyond the mod list
    And no errors were logged

  # The switch is a mod setting, not part of the save.
  @us5 @fr-013 @test-colony @timeout:600
  Scenario: A save made with the mod loads again and the danger is still quiet
    Given the game is saved and loaded again
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 1
    And no errors were logged

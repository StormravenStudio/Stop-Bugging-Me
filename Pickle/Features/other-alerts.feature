Feature: Stop Bugging Me - everything else still pauses
  Spec 001, user story 2, the "another mod's ancient dangers" and "any letter" edge cases, SC-003,
  and FR-011's "the game's own pause on a new map stays". Custom steps: contracts/test-steps.md.

  Every scenario checks before the alert that the game is running and what the automatic pause
  option is, and afterwards that the message really arrived.

  Background:
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"

  @us2 @sc-003 @test-colony
  Scenario: US2.1 - a raid pauses the game
    Given the game is running at speed 3
    When a raid arrives
    Then the raid message has arrived
    And the game is paused
    And no errors were logged

  @us2 @sc-003 @test-colony
  Scenario: US2.2 - ancient danger and raid in the same moment, ancient danger first
    Given an undiscovered ancient danger is on the map
    And the game is running at speed 3
    When an ancient danger discovery and a raid arrive in the same moment, the ancient danger first
    Then the ancient danger message has arrived
    And the raid message has arrived
    And the game is paused
    When the player unpauses the game
    Then the game is still running at speed 3
    And no errors were logged

  @us2 @sc-003 @test-colony
  Scenario: US2.2 - ancient danger and raid in the same moment, raid first
    Given an undiscovered ancient danger is on the map
    And the game is running at speed 3
    When an ancient danger discovery and a raid arrive in the same moment, the raid first
    Then the ancient danger message has arrived
    And the raid message has arrived
    And the game is paused
    When the player unpauses the game
    Then the game is still running at speed 3
    And no errors were logged

  @us2 @sc-003 @test-colony @timeout:180
  Scenario: US2.3 - a raid later, after a quiet discovery, pauses the game
    Given an undiscovered ancient danger is on the map
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the game is still running at speed 1
    When a raid arrives
    Then the raid message has arrived
    And the game is paused
    And no errors were logged

  @us2 @test-colony
  Scenario: US2.4 - another major threat message that is not on the list pauses
    Given the game is running at speed 1
    When a major threat message that is not on the list arrives
    Then the unlisted threat message has arrived
    And the game is paused
    And no errors were logged

  # Stands for another mod's own, different alert that happens to use the same title.
  @us2 @edge @test-colony
  Scenario: Edge - a threat only titled "Ancient danger", from another source, pauses
    Given the game is running at speed 1
    When a major threat message titled like an ancient danger arrives from another source
    Then the unlisted threat message has arrived
    And the game is paused
    And no errors were logged

  # The game uses the same kind of map trigger for other threats. Also stands for what comes out of
  # an opened ancient danger: its alert is a separate one.
  @us2 @edge @test-colony
  Scenario: Edge - the same kind of map trigger sending a different alert pauses
    Given the game is running at speed 1
    When a map trigger of the game's own sends a different major threat
    Then the unlisted threat message has arrived
    And the game is paused
    And no errors were logged

  @us2 @test-colony @timeout:180
  Scenario: US2.5 - alerts and the options page leave the automatic pause option alone
    Given the automatic pause option is set to "any threat"
    And an undiscovered ancient danger is on the map
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the game is still running at speed 1
    When a raid arrives
    Then the game is paused
    When the player opens the mod's options
    And the player clicks the "SBM_AncientDanger" row
    And the player clicks the "SBM_AncientDanger" row
    And the player closes the mod's options
    Then the automatic pause option is still "any threat"
    And no errors were logged

  @us2 @edge @test-colony @timeout:180
  Scenario: Edge - "any letter": the switched-off alert doesn't pause, other letters do
    Given the automatic pause option is set to "any letter"
    And an undiscovered ancient danger is on the map
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 1
    When a good news message arrives
    Then the good news message has arrived
    And the game is paused
    And no errors were logged

  # The pause the game makes when a caravan enters a newly made map ignores the option.
  @us2 @fr-011 @test-colony
  Scenario: FR-011 - the game's own pause on entering a new map stays
    Given the automatic pause option is set to "never"
    And the game is running at speed 3
    When the game makes its pause for a newly made hostile map
    Then the game is paused
    And no errors were logged

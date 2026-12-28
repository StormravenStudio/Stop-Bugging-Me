@us6 @casino @requires:walter.nighthorror
Feature: Stop Bugging Me - the Casino Waves warning on a new map doesn't pause
  Spec 001, user story 6 (change request C1). The no-mod side (the row is not listed) is US3.1 in
  options.feature. Custom steps: contracts/test-steps.md.

  Needs Night Horrors: Casino Waves, without Isekai Creatures. In the normal run Pickle reports
  every scenario here as skipped. In the Casino setup run "-Filter @casino", and the run must report
  0 skipped.

  The warning is sent by the other mod's own method. It can also send one by itself on a map it
  hasn't seen, so the steps judge only messages that arrive after the trigger.

  Background:
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"

  @test-colony
  Scenario: US6 - the warning arrives with its sound and the game keeps its speed
    Then mod "walter.nighthorror" is loaded
    Given the game is running at speed 3
    When Casino Waves sends its arrival warning
    Then the Casino Waves warning has arrived as the other mod wrote it, with its sound
    And the game is still running at speed 3
    And the game is not being forced to normal speed
    And no errors were logged

  @test-colony
  Scenario: US6 - switched on, the warning pauses
    Given the player has switched the pause for "CasinoWarning" on
    And the game is running at speed 1
    When Casino Waves sends its arrival warning
    Then the Casino Waves warning has arrived as the other mod wrote it, with its sound
    And the game is paused
    And no errors were logged

  Scenario: US6 - the options list the warning below ancient danger, switched off
    Then mod "Poupun.IsekaiCreaturesAddon" is not loaded
    And the alert "CasinoWarning" starts with its pause switched off
    When the player opens the mod's options
    Then the options page lists 2 alerts
    And the options page lists "SBM_AncientDanger" first
    And the options page lists "SBM_CasinoWarning" below "SBM_AncientDanger"
    And the options page shows "SBM_AncientDanger" with a cross
    And the options page shows "SBM_CasinoWarning" with a cross
    And no errors were logged

  @edge @test-colony
  Scenario: Edge - a raid after the quiet warning still pauses
    Given the game is running at speed 1
    When Casino Waves sends its arrival warning
    Then the game is still running at speed 1
    When a raid arrives
    Then the raid message has arrived
    And the game is paused
    And no errors were logged

  @edge @test-colony
  Scenario: US6 - a message with the warning's title sent another way pauses
    Given the game is running at speed 1
    When a major threat message with the warning's title arrives from elsewhere
    Then the unlisted threat message has arrived
    And the game is paused
    And no errors were logged

  # Each alert has its own switch.
  @edge @test-colony
  Scenario: FR-004 - switching the ancient danger on leaves the warning quiet
    Given the player has switched the pause for "AncientDanger" on
    And the game is running at speed 1
    When Casino Waves sends its arrival warning
    Then the Casino Waves warning has arrived as the other mod wrote it, with its sound
    And the game is still running at speed 1
    And no errors were logged

Feature: Stop Bugging Me - the player decides, alert by alert
  Spec 001, user story 3, SC-002, and FR-005, FR-006, FR-007, FR-010. US4.5's list check is here
  too. The options page is contracts/options-page.md. Custom steps: contracts/test-steps.md.

  Tick = the alert may pause the game. Cross = it doesn't.

  The steps keep the settings file and the automatic pause option as they were and put them back
  after each scenario. Run without Isekai Creatures (the normal run). In the Isekai setup only
  "-Filter @isekai" is run, so these don't run there.

  @us3 @us4 @no-fixture
  Scenario: US3.1 and US4.5 - a fresh install lists the ancient danger alert only, switched off
    Then mod "Poupun.IsekaiCreaturesAddon" is not loaded
    Given the mod has no saved choices, as on a fresh install
    When the player opens the mod's options
    Then the options page lists 1 alert
    And the options page shows "SBM_AncientDanger" with a cross
    And the options page shows the question "SBM_Question", the explanation "SBM_Explanation" and the closing line "SBM_Unlisted" around the rows
    And no errors were logged

  @us3 @fr-006 @no-fixture
  Scenario: FR-006 - both known alerts start with their pause switched off
    Then the alert "AncientDanger" starts with its pause switched off
    And the alert "IsekaiHuntEngaged" starts with its pause switched off

  @us3 @sc-002 @test-colony @timeout:180
  Scenario: US3.2 - switched on, discovering an ancient danger pauses
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"
    And an undiscovered ancient danger is on the map
    When the player opens the mod's options
    And the player clicks the "SBM_AncientDanger" row
    Then the options page shows "SBM_AncientDanger" with a tick
    When the player closes the mod's options
    Given the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is paused
    And no errors were logged

  @us3 @sc-002 @test-colony @timeout:300
  Scenario: SC-002 - switched on, it pauses every time
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"
    And 3 undiscovered ancient dangers are on the map
    And the player has switched the pause for "AncientDanger" on
    And the game is running at speed 3
    Then colonists discover the ancient dangers one after another, and the game pauses each time
    And 3 ancient danger messages have arrived
    And no errors were logged

  @us3 @fr-007 @test-colony @timeout:300
  Scenario: US3.3 - switched on and then off again, at once and without a restart
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the automatic pause option is set to "major threats"
    And 2 undiscovered ancient dangers are on the map
    When the player opens the mod's options
    And the player clicks the "SBM_AncientDanger" row
    And the player closes the mod's options
    Given the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the game is paused
    When the player opens the mod's options
    And the player clicks the "SBM_AncientDanger" row
    Then the options page shows "SBM_AncientDanger" with a cross
    When the player closes the mod's options
    Given the game is running at speed 1
    When a colonist walks up to the next ancient danger
    Then 2 ancient danger messages have arrived
    And the game is still running at speed 1
    And no errors were logged

  # A restart is stood in for by writing the settings and reading the file back.
  @us3 @fr-007 @no-fixture
  Scenario: US3.4 - a changed switch is still as the player left it after a restart
    Given the mod has no saved choices, as on a fresh install
    When the player opens the mod's options
    And the player clicks the "SBM_AncientDanger" row
    And the player closes the mod's options
    And the mod options are saved and read back from disk
    Then the settings read from disk have "AncientDanger" switched on
    When the player opens the mod's options
    Then the options page shows "SBM_AncientDanger" with a tick
    When the player clicks the "SBM_AncientDanger" row
    And the player closes the mod's options
    And the mod options are saved and read back from disk
    Then the settings read from disk have "AncientDanger" switched off
    And no errors were logged

  @us3 @test-colony @timeout:180
  Scenario: US3.5 - set to never pause, a switched-on alert doesn't pause
    Given a fresh quiet test colony is loaded
    And the mod has no saved choices, as on a fresh install
    And the player has switched the pause for "AncientDanger" on
    And the automatic pause option is set to "never"
    And an undiscovered ancient danger is on the map
    And the game is running at speed 1
    When a colonist walks up to the ancient danger
    Then the ancient danger message has arrived
    And the game is still running at speed 1
    And the automatic pause option is still "never"
    And no errors were logged

  @us3 @fr-010 @no-fixture
  Scenario: FR-010 - an earlier monster hunt choice is kept while that mod is not loaded
    Then mod "Poupun.IsekaiCreaturesAddon" is not loaded
    Given the mod has no saved choices, as on a fresh install
    And the player has switched the pause for "IsekaiHuntEngaged" on
    When the mod options are saved and read back from disk
    And the player opens the mod's options
    Then the options page lists 1 alert
    When the player clicks the "SBM_AncientDanger" row
    And the player closes the mod's options
    And the mod options are saved and read back from disk
    Then the settings read from disk have "IsekaiHuntEngaged" switched on
    And the settings read from disk have "AncientDanger" switched on
    And no errors were logged

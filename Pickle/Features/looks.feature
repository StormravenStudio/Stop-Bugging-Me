Feature: Stop Bugging Me - look states
  One scenario per way the options page can look (contracts/options-page.md, mockup round 1), each
  ending in a named screenshot for the Lead Developer's look check. The mod has nothing else to
  look at: messages are the game's own and unchanged. No save is needed.

  One alert (without Isekai Creatures): run "-Filter @looks" in the normal setup; the two-alert
  scenarios are reported as skipped. Two alerts: run "-Filter @isekai" in the Isekai setup, and
  "-Filter @casino" in the Casino Waves setup.

  @looks @no-fixture
  Scenario: Look - one alert, switched off
    Given the mod has no saved choices, as on a fresh install
    When the player opens the mod's options
    Then the options page lists 1 alert
    And the options page shows "SBM_AncientDanger" with a cross
    And I take a screenshot "options-one-alert-off"

  @looks @no-fixture
  Scenario: Look - one alert, switched on
    Given the mod has no saved choices, as on a fresh install
    And the player has switched the pause for "AncientDanger" on
    When the player opens the mod's options
    Then the options page lists 1 alert
    And the options page shows "SBM_AncientDanger" with a tick
    And I take a screenshot "options-one-alert-on"

  @looks @no-fixture @isekai @requires:Poupun.IsekaiCreaturesAddon
  Scenario: Look - two alerts, both switched off
    Given the mod has no saved choices, as on a fresh install
    When the player opens the mod's options
    Then the options page lists 2 alerts
    And the options page shows "SBM_AncientDanger" with a cross
    And the options page shows "SBM_IsekaiHuntEngaged" with a cross
    And I take a screenshot "options-two-alerts-off"

  @looks @no-fixture @isekai @requires:Poupun.IsekaiCreaturesAddon
  Scenario: Look - two alerts, one on and one off
    Given the mod has no saved choices, as on a fresh install
    And the player has switched the pause for "IsekaiHuntEngaged" on
    When the player opens the mod's options
    Then the options page shows "SBM_AncientDanger" with a cross
    And the options page shows "SBM_IsekaiHuntEngaged" with a tick
    And I take a screenshot "options-two-alerts-mixed"

  @looks @no-fixture @isekai @requires:Poupun.IsekaiCreaturesAddon
  Scenario: Look - two alerts, both switched on
    Given the mod has no saved choices, as on a fresh install
    And the player has switched the pause for "AncientDanger" on
    And the player has switched the pause for "IsekaiHuntEngaged" on
    When the player opens the mod's options
    Then the options page shows "SBM_AncientDanger" with a tick
    And the options page shows "SBM_IsekaiHuntEngaged" with a tick
    And I take a screenshot "options-two-alerts-on"

  @looks @no-fixture @casino @requires:walter.nighthorror
  Scenario: Look - with Casino Waves, both switched off
    Given the mod has no saved choices, as on a fresh install
    When the player opens the mod's options
    Then the options page lists 2 alerts
    And the options page shows "SBM_AncientDanger" with a cross
    And the options page shows "SBM_CasinoWarning" with a cross
    And I take a screenshot "options-casino-off"

  @looks @no-fixture @casino @requires:walter.nighthorror
  Scenario: Look - with Casino Waves, its warning switched on
    Given the mod has no saved choices, as on a fresh install
    And the player has switched the pause for "CasinoWarning" on
    When the player opens the mod's options
    Then the options page shows "SBM_AncientDanger" with a cross
    And the options page shows "SBM_CasinoWarning" with a tick
    And I take a screenshot "options-casino-mixed"

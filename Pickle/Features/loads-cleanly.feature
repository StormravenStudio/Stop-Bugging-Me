Feature: Stop Bugging Me loads cleanly
  The first check after any change: the mod loads on RimWorld 1.7 after Harmony, its text exists,
  and the game logged no errors, and no warnings involving Stop Bugging Me, on the way up
  (spec 001, US5.3, US4.5, SC-006). The mod adds no defs or textures.

  Log rule (as in the studio's other mods): every error fails. A warning fails when its message or
  stack trace involves Stop Bugging Me (its namespace, including the test steps', its package ID,
  its folder or files, or its name). Other warnings are listed in the report with a count, and
  ignored.

  These scenarios need no save: they run at the main menu. Every phase runs this file.

  @smoke @no-fixture
  Scenario: the mod loads after Harmony
    Then mod "stormravenstudio.stopbuggingme" is loaded
    And mod "stormravenstudio.stopbuggingme" loads after "brrainz.harmony"

  @smoke @no-fixture
  Scenario: every piece of text on the options page has a translation key
    Then the text key "SBM_Title" exists
    And the text key "SBM_Question" exists
    And the text key "SBM_Explanation" exists
    And the text key "SBM_AncientDanger" exists
    And the text key "SBM_IsekaiHuntEngaged" exists
    And the text key "SBM_CasinoWarning" exists
    And the text key "SBM_Unlisted" exists

  @smoke @no-fixture
  Scenario: US5.3 and SC-006 - the game starts without errors or warnings from this mod
    Then no errors were logged while the game started
    And no warnings involving Stop Bugging Me were logged while the game started

  # The other authors' mods may log things of their own, so only ours count here.
  @smoke @no-fixture @isekai @requires:Poupun.IsekaiCreaturesAddon
  Scenario: SC-006 - with Isekai Creatures, no errors or warnings from this mod at start-up
    Then mod "stormravenstudio.stopbuggingme" is loaded
    And no errors involving Stop Bugging Me were logged while the game started
    And no warnings involving Stop Bugging Me were logged while the game started

  @smoke @no-fixture @casino @requires:walter.nighthorror
  Scenario: SC-006 - with Casino Waves, no errors or warnings from this mod at start-up
    Then mod "stormravenstudio.stopbuggingme" is loaded
    And no errors involving Stop Bugging Me were logged while the game started
    And no warnings involving Stop Bugging Me were logged while the game started

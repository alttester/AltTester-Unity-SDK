/*
    Copyright(C) 2026 Altom Consulting
*/

package com.alttester;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import org.junit.jupiter.api.Test;

public class TestsServerVersion {

  @Test
  public void testSupportedServerVersions() {
    assertTrue(AltDriver.isServerVersionSupported("2.4.1", "2.4.1"));
    assertTrue(AltDriver.isServerVersionSupported("2.4.0", "2.4.3"));
    assertTrue(AltDriver.isServerVersionSupported("2.4.7", "2.4.0"));
    assertTrue(AltDriver.isServerVersionSupported("2.4.1-hotfix.1", "2.4.1"));
    assertTrue(AltDriver.isServerVersionSupported("1.3.0", "2.4.1"));
    assertTrue(AltDriver.isServerVersionSupported("1.0.0", "2.4.1"));
  }

  @Test
  public void testUnsupportedServerVersions() {
    assertFalse(AltDriver.isServerVersionSupported("2.3.2", "2.4.1"));
    assertFalse(AltDriver.isServerVersionSupported("2.5.0", "2.4.1"));
    assertFalse(AltDriver.isServerVersionSupported("2.2.0", "2.4.1"));
    assertFalse(AltDriver.isServerVersionSupported("3.4.1", "2.4.1"));
    assertFalse(AltDriver.isServerVersionSupported("", "2.4.1"));
    assertFalse(AltDriver.isServerVersionSupported("unknown", "2.4.1"));
  }
}

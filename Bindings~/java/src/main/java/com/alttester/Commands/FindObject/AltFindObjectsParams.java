/*
    Copyright(C) 2026 Altom Consulting
*/

package com.alttester.Commands.FindObject;

import com.alttester.AltDriver;
import com.alttester.AltDriver.By;
import com.alttester.AltMessage;

public class AltFindObjectsParams extends AltMessage {

  public static class Builder {
    private By by;
    private String value;
    private By cameraBy = By.NAME;
    private String cameraValue = "";
    private boolean enabled = true;
    private boolean withText = false;

    public Builder(AltDriver.By by, String value) {
      this.by = by;
      this.value = value;
    }

    public AltFindObjectsParams.Builder isEnabled(boolean enabled) {
      this.enabled = enabled;
      return this;
    }

    public AltFindObjectsParams.Builder withCamera(By cameraBy, String cameraValue) {
      this.cameraBy = cameraBy;
      this.cameraValue = cameraValue;
      return this;
    }

    /**
     * If true, each returned object also carries its text in {@link com.alttester.AltObject#text} (null for
     * objects without text). If the SDK in the app is too old to send texts, the driver reads them
     * with one getText call per object. Defaults to false.
     */
    public AltFindObjectsParams.Builder withText(boolean withText) {
      this.withText = withText;
      return this;
    }

    public AltFindObjectsParams build() {
      AltFindObjectsParams altFindObjectsParameters = new AltFindObjectsParams();
      altFindObjectsParameters.by = this.by;
      altFindObjectsParameters.value = this.value;
      altFindObjectsParameters.cameraBy = this.cameraBy;
      altFindObjectsParameters.cameraValue = this.cameraValue;
      altFindObjectsParameters.enabled = this.enabled;
      altFindObjectsParameters.setWithText(this.withText);
      return altFindObjectsParameters;
    }
  }

  private AltFindObjectsParams() {}

  public String getValue() {
    return value;
  }

  public void setValue(String value) {
    this.value = value;
  }

  public String getCameraValue() {
    return cameraValue;
  }

  public void setCameraValue(String cameraValue) {
    this.cameraValue = cameraValue;
  }

  private AltDriver.By by;
  private String path;
  private By cameraBy;
  private String cameraPath;
  private boolean enabled;
  private Boolean withText;
  private String value;
  private String cameraValue;

  public AltDriver.By getBy() {
    return by;
  }

  public void setBy(AltDriver.By by) {
    this.by = by;
  }

  public String getPath() {
    return path;
  }

  public void setPath(String path) {
    this.path = path;
  }

  public By getCameraBy() {
    return cameraBy;
  }

  public void setCameraBy(By cameraBy) {
    this.cameraBy = cameraBy;
  }

  public String getCameraPath() {
    return cameraPath;
  }

  public void setCameraPath(String cameraPath) {
    this.cameraPath = cameraPath;
  }

  public boolean isEnabled() {
    return enabled;
  }

  public void setEnabled(boolean enabled) {
    this.enabled = enabled;
  }

  public boolean isWithText() {
    return withText != null && withText;
  }

  public void setWithText(boolean withText) {
    // Null is left out of the request, so the request is unchanged unless texts are asked for.
    this.withText = withText ? Boolean.TRUE : null;
  }
}

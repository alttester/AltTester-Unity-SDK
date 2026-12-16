/*
    Copyright(C) 2026 Altom Consulting
*/

package com.alttester.Commands.FindObject;

import com.alttester.AltDriver.By;
import com.alttester.AltMessage;

public class AltGetAllElementsParams extends AltMessage {

  public static class Builder {
    private By cameraBy = By.NAME;
    private String cameraValue = "";
    private boolean enabled = true;
    private boolean withText = false;

    public Builder() {}

    public AltGetAllElementsParams.Builder isEnabled(boolean enabled) {
      this.enabled = enabled;
      return this;
    }

    public AltGetAllElementsParams.Builder withCamera(By cameraBy, String cameraValue) {
      this.cameraValue = cameraValue;
      this.cameraBy = cameraBy;
      return this;
    }

    /**
     * If true, each returned object also carries its text in {@link com.alttester.AltObject#text} (null for
     * objects without text). If the SDK in the app is too old to send texts, the driver reads them
     * with one getText call per object. Defaults to false.
     */
    public AltGetAllElementsParams.Builder withText(boolean withText) {
      this.withText = withText;
      return this;
    }

    public AltGetAllElementsParams build() {
      AltGetAllElementsParams altGetAllElementsParameters = new AltGetAllElementsParams();
      altGetAllElementsParameters.cameraBy = this.cameraBy;
      altGetAllElementsParameters.cameraValue = this.cameraValue;
      altGetAllElementsParameters.enabled = this.enabled;
      altGetAllElementsParameters.setWithText(this.withText);
      return altGetAllElementsParameters;
    }
  }

  private AltGetAllElementsParams() {}

  public String getCameraValue() {
    return cameraValue;
  }

  public void setCameraValue(String cameraValue) {
    this.cameraValue = cameraValue;
  }

  private By cameraBy;
  private boolean enabled;
  private Boolean withText;
  private String cameraValue;

  public By getCameraBy() {
    return cameraBy;
  }

  public void setCameraBy(By cameraBy) {
    this.cameraBy = cameraBy;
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

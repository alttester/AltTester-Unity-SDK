/*
    Copyright(C) 2026 Altom Consulting
*/

package com.alttester.Commands;

import com.alttester.AltDriver;
import com.alttester.AltMessage;
import com.alttester.AltObject;
import com.alttester.IMessageHandler;
import com.alttester.altTesterExceptions.AltException;
import com.alttester.altTesterExceptions.CommandResponseTimeoutException;
import com.alttester.altTesterExceptions.ConnectionException;
import com.google.gson.Gson;
import com.google.gson.JsonArray;
import com.google.gson.JsonElement;
import com.google.gson.JsonObject;

public class AltCommandReturningAltObjects extends AltBaseCommand {

  public AltCommandReturningAltObjects(IMessageHandler messageHandler) {
    super(messageHandler);
  }

  protected AltObject ReceiveAltObject(AltMessage altMessage) {
    AltObject altObject = recvall(altMessage, AltObject.class);
    if (altObject != null) altObject.setMesssageHandler(messageHandler);
    return altObject;
  }

  protected AltObject[] ReceiveListOfAltObjects(AltMessage altMessage) {
    AltObject[] altObjects = recvall(altMessage, AltObject[].class);
    for (AltObject altObject : altObjects) {
      altObject.setMesssageHandler(messageHandler);
    }
    return altObjects;
  }

  /**
   * Like ReceiveListOfAltObjects, for a request sent with withText: also reads each row's "text".
   * If the SDK is too old to send texts, reads them with one getText call per object.
   */
  protected AltObject[] ReceiveListOfAltObjectsWithText(AltMessage altMessage) {
    JsonArray rows = recvall(altMessage, JsonArray.class);
    Gson gson = new Gson();
    AltObject[] altObjects = new AltObject[rows.size()];
    for (int i = 0; i < rows.size(); i++) {
      JsonObject row = rows.get(i).getAsJsonObject();
      AltObject altObject = gson.fromJson(row, AltObject.class);
      altObject.setMesssageHandler(messageHandler);
      if (row.has("text")) {
        JsonElement text = row.get("text");
        altObject.text = text.isJsonNull() ? null : text.getAsString();
        altObject.textSent = true;
      }
      altObjects[i] = altObject;
    }

    if (!AltDriver.rowsCarryText(altObjects)) {
      for (AltObject altObject : altObjects) {
        String text;
        try {
          text = altObject.getText();
        } catch (CommandResponseTimeoutException | ConnectionException e) {
          throw e;
        } catch (AltException e) {
          text = null; // the object has no text
        }
        altObject.text = text;
      }
    }
    return altObjects;
  }
}

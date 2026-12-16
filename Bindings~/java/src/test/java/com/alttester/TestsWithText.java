/*
    Copyright(C) 2026 Altom Consulting
*/

package com.alttester;

import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNull;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.alttester.Commands.AltCommands.NotificationType;
import com.alttester.Commands.FindObject.AltFindObjects;
import com.alttester.Commands.FindObject.AltFindObjectsParams;
import com.alttester.Commands.FindObject.AltFindObjectsWhichContain;
import com.alttester.Commands.FindObject.AltGetAllElements;
import com.alttester.Commands.FindObject.AltGetAllElementsParams;
import com.alttester.Notifications.INotificationCallbacks;
import com.alttester.altTesterExceptions.CommandResponseTimeoutException;
import com.alttester.altTesterExceptions.PropertyNotFoundException;
import com.google.gson.Gson;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.LinkedList;
import java.util.List;
import org.junit.jupiter.api.Test;

/** withText tests that need no running game: requests, reading texts, and the old-SDK fallback. */
public class TestsWithText {

  /** Records what the driver sends and answers each command with the next canned reply. */
  static class ScriptedMessageHandler implements IMessageHandler {
    final List<JsonObject> sent = new ArrayList<>();
    final LinkedList<Object> replies = new LinkedList<>();

    ScriptedMessageHandler(Object... replies) {
      this.replies.addAll(Arrays.asList(replies));
    }

    @Override
    public <T> T receive(AltMessage altMessage, Class<T> type) {
      Object reply = replies.removeFirst();
      if (reply instanceof RuntimeException) throw (RuntimeException) reply;
      return new Gson().fromJson((String) reply, type);
    }

    @Override
    public void send(AltMessage altMessage) {
      sent.add(JsonParser.parseString(new Gson().toJson(altMessage)).getAsJsonObject());
    }

    List<String> commandNames() {
      List<String> names = new ArrayList<>();
      for (JsonObject message : sent) names.add(message.get("commandName").getAsString());
      return names;
    }

    @Override
    public void onMessage(String message) {}

    @Override
    public void setCommandTimeout(int timeout) {}

    @Override
    public void addNotificationListener(
        NotificationType notificationType, INotificationCallbacks callbacks, boolean overwrite) {}

    @Override
    public void removeNotificationListener(NotificationType notificationType) {}

    @Override
    public double getDelayAfterCommand() {
      return 0;
    }

    @Override
    public void setDelayAfterCommand(double delay) {}

    @Override
    public void setImplicitTimeout(double value) {}

    @Override
    public double getImplicitTimeout() {
      return -1;
    }
  }

  static final String ROWS_WITH_TEXT =
      "[{\"name\":\"Settings\",\"id\":1,\"text\":\"Settings\"},"
          + "{\"name\":\"Empty\",\"id\":2,\"text\":\"\"},"
          + "{\"name\":\"Cube\",\"id\":3,\"text\":null}]";

  static final String ROWS_FROM_OLD_SDK =
      "[{\"name\":\"Settings\",\"id\":1},{\"name\":\"Cube\",\"id\":3}]";

  static AltFindObjectsParams params(boolean withText) {
    return new AltFindObjectsParams.Builder(AltDriver.By.NAME, "x").withText(withText).build();
  }

  static String[] texts(AltObject[] objects) {
    String[] texts = new String[objects.length];
    for (int i = 0; i < objects.length; i++) texts[i] = objects[i].text;
    return texts;
  }

  @Test
  public void testWithoutWithTextNothingIsAdded() {
    ScriptedMessageHandler handler = new ScriptedMessageHandler("[]", "[]", "[]");

    new AltFindObjects(handler, new AltFindObjectsParams.Builder(AltDriver.By.NAME, "x").build())
        .Execute();
    new AltFindObjectsWhichContain(handler, params(false)).Execute();
    new AltGetAllElements(handler, new AltGetAllElementsParams.Builder().build()).Execute();

    for (JsonObject message : handler.sent) {
      assertFalse(message.has("withText"), message.toString());
      assertEquals("findObjects", message.get("commandName").getAsString());
    }
  }

  @Test
  public void testWithTextIsSent() {
    ScriptedMessageHandler handler = new ScriptedMessageHandler("[]", "[]", "[]");

    new AltFindObjects(handler, params(true)).Execute();
    new AltFindObjectsWhichContain(handler, params(true)).Execute();
    new AltGetAllElements(handler, new AltGetAllElementsParams.Builder().withText(true).build())
        .Execute();

    for (JsonObject message : handler.sent) {
      assertTrue(message.get("withText").getAsBoolean(), message.toString());
    }
    assertEquals("//*", handler.sent.get(2).get("path").getAsString());
  }

  @Test
  public void testTextsComeFromTheRows() {
    ScriptedMessageHandler handler = new ScriptedMessageHandler(ROWS_WITH_TEXT, ROWS_WITH_TEXT);

    AltObject[] found = new AltFindObjects(handler, params(true)).Execute();
    AltObject[] contained = new AltFindObjectsWhichContain(handler, params(true)).Execute();

    for (AltObject[] objects : new AltObject[][] {found, contained}) {
      assertArrayEquals(new String[] {"Settings", "", null}, texts(objects));
      for (AltObject object : objects) assertTrue(object.textSent);
      assertTrue(AltDriver.rowsCarryText(objects));
    }
    assertEquals(Arrays.asList("findObjects", "findObjects"), handler.commandNames());
  }

  @Test
  public void testWithoutWithTextThereIsNoText() {
    ScriptedMessageHandler handler = new ScriptedMessageHandler(ROWS_WITH_TEXT);

    AltObject[] objects = new AltFindObjects(handler, params(false)).Execute();

    for (AltObject object : objects) {
      assertNull(object.text);
      assertFalse(object.textSent);
    }
    assertFalse(AltDriver.rowsCarryText(objects));
  }

  @Test
  public void testOldSdkFallsBackToGetText() {
    ScriptedMessageHandler handler =
        new ScriptedMessageHandler(
            ROWS_FROM_OLD_SDK,
            "\"Settings\"",
            new PropertyNotFoundException("No valid text property could be found"));

    AltObject[] objects = new AltFindObjects(handler, params(true)).Execute();

    assertArrayEquals(new String[] {"Settings", null}, texts(objects));
    assertFalse(AltDriver.rowsCarryText(objects)); // tells that the SDK sent no texts
    assertEquals(Arrays.asList("findObjects", "getText", "getText"), handler.commandNames());
  }

  @Test
  public void testFallbackDoesNotHideATimeout() {
    ScriptedMessageHandler handler =
        new ScriptedMessageHandler(ROWS_FROM_OLD_SDK, new CommandResponseTimeoutException());

    assertThrows(
        CommandResponseTimeoutException.class,
        () -> new AltFindObjects(handler, params(true)).Execute());
  }

  @Test
  public void testNoObjectsMeansNoFallback() {
    ScriptedMessageHandler handler = new ScriptedMessageHandler("[]");

    assertEquals(0, new AltFindObjects(handler, params(true)).Execute().length);
    assertEquals(1, handler.sent.size());
  }

  @Test
  public void testRowsCarryText() {
    AltObject withText = new AltObject();
    withText.textSent = true;
    AltObject withoutText = new AltObject();

    assertTrue(AltDriver.rowsCarryText(new AltObject[] {withoutText, withText}));
    assertFalse(AltDriver.rowsCarryText(new AltObject[] {withoutText}));
    assertFalse(AltDriver.rowsCarryText(new AltObject[0]));
    assertFalse(AltDriver.rowsCarryText(null));
  }

  @Test
  public void testTextIsNotSentBackToTheSdk() {
    AltObject object = new AltObject();
    object.text = "Settings";
    object.textSent = true;

    JsonObject json = JsonParser.parseString(new Gson().toJson(object)).getAsJsonObject();

    assertFalse(json.has("text"));
    assertFalse(json.has("textSent"));
  }
}

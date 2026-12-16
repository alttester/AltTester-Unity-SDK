/*
    Copyright(C) 2026 Altom Consulting
*/

package com.alttester.Commands.UnityCommand;

import com.alttester.AltMessage;
import com.alttester.Commands.AltBaseCommand;
import com.alttester.IMessageHandler;

/**
 * Asks the instrumented application for its screen size. The SDK answers with
 * the size it renders at (Screen.width/Screen.height in Unity, the game
 * viewport size in Unreal), so the command works on every engine the driver
 * supports.
 */
public class AltGetApplicationScreenSize extends AltBaseCommand {

  private static class ScreenSize {
    float x;
    float y;
  }

  public AltGetApplicationScreenSize(IMessageHandler messageHandler) {
    super(messageHandler);
  }

  public int[] Execute() {
    AltMessage altMessage = new AltMessage();
    altMessage.setCommandName("getApplicationScreenSize");
    SendCommand(altMessage);
    ScreenSize size = recvall(altMessage, ScreenSize.class);
    return new int[] { (int) size.x, (int) size.y };
  }
}

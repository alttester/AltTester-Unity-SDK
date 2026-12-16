/*
    Copyright(C) 2026 Altom Consulting

    This program is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program. If not, see <https://www.gnu.org/licenses/>.
*/

using System.Collections.Generic;
using AltTester.AltTesterUnitySDK.InputModule;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Scripting;

/// <summary>
/// Responds to every uGUI input event and writes each one to a log shared by all loggers, as
/// "ObjectName:Event", in the order they arrive. The driver tests clear the log, do a gesture, and
/// check the events and their order against what Unity's own input modules send.
/// It also reports what a gesture leaves behind (selection, touches, mouse button), see State.
/// </summary>
[Preserve]
public class AltExampleEventLogger : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler,
    IPointerDownHandler, IPointerUpHandler, IPointerClickHandler,
    IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IScrollHandler, ISelectHandler, IDeselectHandler, IMoveHandler, ISubmitHandler, ICancelHandler
{
    private static readonly List<string> entries = new List<string>();

    /// <summary>The events logged since the last Clear, comma-separated, e.g. "A:Enter,A:Down,A:InitializePotentialDrag".</summary>
    [Preserve]
    public static string Log => string.Join(",", entries);

    [Preserve]
    public static void Clear() => entries.Clear();

    /// <summary>
    /// What the last gesture left behind, e.g. "selected=;touches=0;mouseHeld=False;sdkMouseDown=False".
    /// After a gesture has ended, all four should be empty, 0 or False unless a Selectable was pressed.
    /// </summary>
    [Preserve]
    public static string State
    {
        get
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return "selected=" + (selected != null ? selected.name : "") +
                ";touches=" + Input.touchCount +
                ";mouseHeld=" + Input.GetMouseButton(0) +
                ";sdkMouseDown=" + (AltInput.MouseDownPointerEventData != null);
        }
    }

    private void log(string eventName) => entries.Add(name + ":" + eventName);

    public void OnPointerEnter(PointerEventData eventData) => log("Enter");
    public void OnPointerExit(PointerEventData eventData) => log("Exit");
    public void OnPointerMove(PointerEventData eventData) => log("Move");
    public void OnPointerDown(PointerEventData eventData) => log("Down");
    public void OnPointerUp(PointerEventData eventData) => log("Up");
    public void OnPointerClick(PointerEventData eventData) => log("Click");
    public void OnInitializePotentialDrag(PointerEventData eventData) => log("InitializePotentialDrag");
    public void OnBeginDrag(PointerEventData eventData) => log("BeginDrag");
    public void OnDrag(PointerEventData eventData) => log("Drag");
    public void OnEndDrag(PointerEventData eventData) => log("EndDrag");
    public void OnDrop(PointerEventData eventData) => log("Drop");
    public void OnScroll(PointerEventData eventData) => log("Scroll");
    public void OnSelect(BaseEventData eventData) => log("Select");
    public void OnDeselect(BaseEventData eventData) => log("Deselect");
    public void OnMove(AxisEventData eventData) => log("NavigationMove");
    public void OnSubmit(BaseEventData eventData) => log("Submit");
    public void OnCancel(BaseEventData eventData) => log("Cancel");

    // Unity sends these only to objects with a Collider, never to UI. Logged so the tests notice if they arrive anyway.
    private void OnMouseDown() => log("OnMouseDown");
    private void OnMouseUp() => log("OnMouseUp");
    private void OnMouseUpAsButton() => log("OnMouseUpAsButton");
    private void OnMouseDrag() => log("OnMouseDrag");
    private void OnMouseEnter() => log("OnMouseEnter");
    private void OnMouseExit() => log("OnMouseExit");
}

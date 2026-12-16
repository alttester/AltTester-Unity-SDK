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
using System.Linq;
using System.Threading;
using NUnit.Framework;

namespace AltTester.AltTesterSDK.Driver.Tests
{
    /// <summary>
    /// Checks the input events a gesture sends, and their order, against what Unity's StandaloneInputModule sends.
    /// Scene 3 has three AltExampleEventLogger objects that log every uGUI event to one shared list:
    /// "Event Logger A" and "Event Logger B", and "Event Logger Parent" with a plain child, "Event Logger Child".
    /// Each test also checks that the gesture left nothing behind (selection, touches, mouse button).
    /// </summary>
    [TestFixture]
    [Timeout(20000)]
    public class TestForScene3EventLogger : TestBase
    {
        private const string Logger = "AltExampleEventLogger";
        private const string Assembly = "Assembly-CSharp";
        private const string NothingLeft = "selected=;touches=0;mouseHeld=False;sdkMouseDown=False";

        // The events a press, a drag and a release send. Hover events (Enter, Exit, Move) are checked separately.
        private static readonly string[] PressAndDrag = { "Down", "Up", "Click", "InitializePotentialDrag", "BeginDrag", "Drag", "EndDrag", "Drop" };

        private AltVector2 a, b, child;

        public TestForScene3EventLogger()
        {
            sceneName = "Scene 3 Drag And Drop";
        }

        [SetUp]
        public override void SetUp()
        {
            base.SetUp();
            a = altDriver.FindObject(By.NAME, "Event Logger A").GetScreenPosition();
            b = altDriver.FindObject(By.NAME, "Event Logger B").GetScreenPosition();
            child = altDriver.FindObject(By.NAME, "Event Logger Child").GetScreenPosition();
            clearLog();
        }

        private void clearLog()
        {
            altDriver.CallStaticMethod<string>(Logger, "Clear", Assembly, new object[] { });
        }

        private List<string> loggedEvents()
        {
            Thread.Sleep(200); // the release is applied at the start of the next frame
            var log = altDriver.GetStaticProperty<string>(Logger, "Log", Assembly);
            return string.IsNullOrEmpty(log) ? new List<string>() : log.Split(',').ToList();
        }

        /// <summary>The logged events of the given types, e.g. "A:Down, A:Up", with "Event Logger " removed.</summary>
        private static string only(IEnumerable<string> events, string[] types, bool collapseDrags = false)
        {
            var kept = events
                .Select(e => e.Replace("Event Logger ", ""))
                .Where(e => types.Contains(e.Substring(e.IndexOf(':') + 1)))
                .ToList();
            if (collapseDrags)
                kept = kept.Where((e, i) => i == 0 || !(e.EndsWith(":Drag") && kept[i - 1] == e)).ToList();
            return string.Join(", ", kept);
        }

        private void assertNothingLeftBehind()
        {
            Assert.AreEqual(NothingLeft, altDriver.GetStaticProperty<string>(Logger, "State", Assembly));
        }

        private void touchDrag(AltVector2 from, params AltVector2[] through)
        {
            var finger = altDriver.BeginTouch(from);
            foreach (var point in through)
                altDriver.MoveTouch(finger, point);
            altDriver.EndTouch(finger);
        }

        [Test]
        public void TestTouchWithoutMove()
        {
            touchDrag(a);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:Up, A:Click", only(loggedEvents(), PressAndDrag));
            assertNothingLeftBehind();
        }

        // OnDrop before OnEndDrag, OnPointerUp on the pressed object at release, and one OnDrag per move.
        [Test]
        public void TestTouchDragOntoAnotherObject()
        {
            touchDrag(a, b);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:BeginDrag, A:Drag, A:Up, B:Drop, A:EndDrag",
                only(loggedEvents(), PressAndDrag));
            assertNothingLeftBehind();
        }

        [Test]
        public void TestTouchDragSendsOneDragPerMove()
        {
            var middle = new AltVector2((a.x + b.x) / 2, (a.y + b.y) / 2);
            touchDrag(a, new AltVector2(a.x + 30, a.y), middle, b);

            Assert.AreEqual(3, loggedEvents().Count(e => e == "Event Logger A:Drag"));
            assertNothingLeftBehind();
        }

        // Unity clicks when the touch is released over the object it pressed, even after a drag.
        [Test]
        public void TestTouchDragReleasedOnTheSameObject()
        {
            touchDrag(a, new AltVector2(a.x + 30, a.y));

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:BeginDrag, A:Drag, A:Up, A:Click, A:Drop, A:EndDrag",
                only(loggedEvents(), PressAndDrag));
            assertNothingLeftBehind();
        }

        // HoldButton is a swipe to the same point: the pointer never moves, so it is a press and a click, not a drag.
        [Test]
        public void TestHoldButtonSendsNoDrag()
        {
            altDriver.HoldButton(a, 0.5f);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:Up, A:Click", only(loggedEvents(), PressAndDrag));
            assertNothingLeftBehind();
        }

        [Test]
        public void TestSwipeOntoAnotherObject()
        {
            altDriver.Swipe(a, b, 0.5f);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:BeginDrag, A:Drag, A:Up, B:Drop, A:EndDrag",
                only(loggedEvents(), PressAndDrag, collapseDrags: true));
            assertNothingLeftBehind();
        }

        [Test]
        public void TestMultipointSwipeOntoAnotherObject()
        {
            var middle = new AltVector2((a.x + b.x) / 2, (a.y + b.y) / 2);
            altDriver.MultipointSwipe(new[] { a, middle, b }, 0.5f);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:BeginDrag, A:Drag, A:Up, B:Drop, A:EndDrag",
                only(loggedEvents(), PressAndDrag, collapseDrags: true));
            assertNothingLeftBehind();
        }

        [Test]
        public void TestMouseDragOntoAnotherObject()
        {
            altDriver.MoveMouse(a, 0.1f);
            clearLog();
            altDriver.KeyDown(AltKeyCode.Mouse0);
            altDriver.MoveMouse(b, 0.2f);
            altDriver.KeyUp(AltKeyCode.Mouse0);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:BeginDrag, A:Drag, A:Up, B:Drop, A:EndDrag",
                only(loggedEvents(), PressAndDrag, collapseDrags: true));
            assertNothingLeftBehind();
        }

        // The child has no handlers, so Unity sends everything to the parent that has them.
        [Test]
        public void TestTouchDragFromAChildGoesToItsParent()
        {
            touchDrag(child, b);

            Assert.AreEqual("Parent:Down, Parent:InitializePotentialDrag, Parent:BeginDrag, Parent:Drag, Parent:Up, B:Drop, Parent:EndDrag",
                only(loggedEvents(), PressAndDrag));
            assertNothingLeftBehind();
        }

        // An ended touch must not leave the mouse button held: moving the mouse afterwards starts no drag.
        [Test]
        public void TestMouseMoveAfterTouchDragSendsNoDrag()
        {
            touchDrag(a, b);
            loggedEvents();
            clearLog();
            altDriver.MoveMouse(a, 0.2f);
            altDriver.MoveMouse(b, 0.2f);

            Assert.AreEqual("", only(loggedEvents(), PressAndDrag));
            assertNothingLeftBehind();
        }

        [Test]
        public void TestScroll()
        {
            altDriver.MoveMouse(a, 0.1f);
            clearLog();
            altDriver.Scroll(2, 0.2f);

            Assert.That(only(loggedEvents(), new[] { "Scroll" }), Does.StartWith("A:Scroll"));
            assertNothingLeftBehind();
        }

        // ---- Known differences from Unity, not fixed yet. Remove [Ignore] when fixed. ----

        [Test]
        [Ignore("Known difference from Unity: the touch and the SDK's mouse hover both send OnPointerEnter, so it arrives twice.")]
        public void TestTouchSendsEnterOnceAndExitOnRelease()
        {
            touchDrag(a);

            Assert.AreEqual("A:Enter, A:Down, A:InitializePotentialDrag, A:Up, A:Click, A:Exit",
                only(loggedEvents(), new[] { "Enter", "Exit", "Down", "Up", "Click", "InitializePotentialDrag" }));
        }

        [Test]
        [Ignore("Known difference from Unity: Tap sends OnInitializePotentialDrag before OnPointerDown.")]
        public void TestTapSendsDownBeforeInitializePotentialDrag()
        {
            altDriver.Tap(a);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:Up, A:Click", only(loggedEvents(), PressAndDrag));
        }

        [Test]
        [Ignore("Known difference from Unity: the SDK's mouse hover also sends OnPointerEnter/OnPointerExit during a touch, so they are duplicated.")]
        public void TestTouchDragSendsExitAndEnterWhenThePointerMoves()
        {
            touchDrag(a, b);

            Assert.AreEqual("A:Enter, A:Down, A:InitializePotentialDrag, A:Exit, B:Enter, A:BeginDrag, A:Drag, A:Up, B:Drop, A:EndDrag, B:Exit",
                only(loggedEvents(), new[] { "Enter", "Exit" }.Concat(PressAndDrag).ToArray()));
        }

        [Test]
        [Ignore("Known difference from Unity: a mouse click sends OnPointerExit although the mouse is still over the object.")]
        public void TestMouseClickSendsNoExit()
        {
            altDriver.MoveMouse(a, 0.1f);
            clearLog();
            altDriver.Click(a);

            Assert.AreEqual("A:Down, A:InitializePotentialDrag, A:Up, A:Click",
                only(loggedEvents(), new[] { "Enter", "Exit", "Down", "Up", "Click", "InitializePotentialDrag" }));
        }
    }
}

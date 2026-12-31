// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
import QtQuick
import QtTest
import app.nectarlink

// Glass's frame: a side bar with names beside its icons once there's room for
// one, and the band the title bar is on, which the page scrolls under.
Item {
    id: root
    width: 1140
    height: 700

    NavRail {
        id: rail
        height: root.height
        page: "home"
        messagesBadge: 3
        currentDeviceName: "Pixel 9"
    }
    Item {
        id: page
        x: 300
        width: 600
        height: root.height
        property int clicks: 0
        Flickable {
            id: flick
            anchors.fill: parent
            contentHeight: 4000
            boundsBehavior: Flickable.StopAtBounds
            MouseArea { width: 600; height: 4000; onClicked: page.clicks++ }
        }
    }
    TitleBand {
        id: band
        visible: Theme.barFloats
        page: page
        x: 300
        width: 600
    }

    TestCase {
        name: "GlassFrame"
        when: windowShown

        function init() {
            Preferences.theme = "glass"
            Theme.roomForSideBar = true
            wait(50)
        }
        function cleanup() {
            Theme.roomForSideBar = false
            Preferences.theme = "bloom"
        }

        // The home page's item in the bar, by its name.
        function item() {
            const label = findChild(rail, "navLabel")
            verify(label)
            return label.parent
        }

        function test_names_stand_beside_the_icons() {
            compare(Theme.railWidth, 216)
            const home = item()
            const label = findChild(home, "navLabel")
            const icon = findChild(home, "navIcon")
            verify(home.wide && label.visible)
            const at = (i) => i.mapToItem(home, 0, 0)
            verify(at(label).x >= at(icon).x + icon.width, "beside it")
            verify(Math.abs(at(label).y + label.height / 2 - home.height / 2) <= 1, "level with the row")
            home.iconOnly = true
            verify(label.visible, "in the shortest window too")
            verify(home.height >= 28)
        }

        function test_a_narrow_window_has_the_rail() {
            Theme.roomForSideBar = false
            compare(Theme.railWidth, Theme.layout.railWidth)
            const home = item()
            verify(!home.wide)
            const label = findChild(home, "navLabel")
            verify(label.y > findChild(home, "navIcon").height, "under the icon")
        }

        function test_other_themes_keep_their_rail_and_bar() {
            for (const theme of ["bloom", "graphite", "hive", "fluent"]) {
                Preferences.theme = theme
                verify(!Theme.sideBar, theme)
                compare(Theme.railWidth, Theme.layout.railWidth)
                compare(Theme.topBarHeight, Theme.layout.topBarHeight)
                compare(Theme.barInset, 0)
                verify(!band.visible)
            }
        }

        function test_the_page_starts_under_the_bar_and_scrolls_through_it() {
            compare(Theme.pageTop, Theme.layout.pageTop + band.height)
            flick.contentY = 0
            const before = page.clicks
            mouseClick(band, 200, band.height / 2)
            compare(page.clicks, before, "what's under the bar takes no click")
            mouseClick(page, 200, band.height + 40)
            compare(page.clicks, before + 1)
            mouseWheel(band, 200, band.height / 2, 0, -240)
            tryVerify(() => flick.contentY > 0, 1000, "but the wheel scrolls it")
        }

        function test_dragging_the_window_ignores_what_is_under_the_bar() {
            // NativeWindow looks for it by this name.
            compare(band._nl_caption_cover, true)
        }
    }
}

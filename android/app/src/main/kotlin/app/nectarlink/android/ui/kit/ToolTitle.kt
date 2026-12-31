// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.annotation.DrawableRes
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.layout.Layout
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.res.stringResource
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Constraints
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import app.nectarlink.android.R
import app.nectarlink.android.ui.icons.NectarIcons
import app.nectarlink.android.ui.theme.LocalGlassTheme

/** A tool's title: what it is, and under it which device it's for and whether that's connected. */
@Composable
fun ToolTitle(tool: String, deviceName: String, online: Boolean, modifier: Modifier = Modifier) {
    val state = stringResource(if (online) R.string.link_online else R.string.widget_pc_offline)
    val glass = LocalGlassTheme.current
    Column(
        modifier.semantics(mergeDescendants = true) { heading() },
        horizontalAlignment = if (glass) Alignment.CenterHorizontally else Alignment.Start,
    ) {
        Text(
            tool,
            style = if (glass) MaterialTheme.typography.titleMedium else MaterialTheme.typography.titleLarge,
            maxLines = 1,
            overflow = TextOverflow.Ellipsis,
        )
        Text(
            "$deviceName · $state",
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            textAlign = if (glass) TextAlign.Center else null,
            maxLines = 2,
            overflow = TextOverflow.Ellipsis,
        )
    }
}

/**
 * The top of a tool's screen: Back, [ToolTitle] and its few buttons ([ToolBarButton]). In Glass
 * those sit on glass at either end, with the title in the middle of the screen.
 */
@Composable
internal fun ToolBar(
    tool: String,
    deviceName: String,
    online: Boolean,
    onBack: () -> Unit,
    modifier: Modifier = Modifier,
    trailing: (@Composable RowScope.() -> Unit)? = null,
) {
    if (LocalGlassTheme.current) {
        GlassToolBar(modifier, onBack, trailing) { ToolTitle(tool, deviceName, online) }
        return
    }
    Row(modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
        IconButton(onClick = onBack) {
            Icon(painterResource(NectarIcons.Back), contentDescription = stringResource(R.string.action_back))
        }
        Spacer(Modifier.width(4.dp))
        ToolTitle(tool, deviceName, online, Modifier.weight(1f))
        trailing?.invoke(this)
    }
}

/** One of a [ToolBar]'s buttons; [size] and [iconSize] are for the looks without glass. */
@Composable
internal fun ToolBarButton(
    @DrawableRes icon: Int,
    label: String,
    onClick: () -> Unit,
    size: Dp = 48.dp,
    iconSize: Dp = 24.dp,
) {
    if (LocalGlassTheme.current) {
        GlassBarButton(icon, label, onClick)
    } else {
        IconButton(onClick = onClick, modifier = Modifier.size(size)) {
            Icon(painterResource(icon), contentDescription = label, modifier = Modifier.size(iconSize))
        }
    }
}

/** Puts the title in the middle of the bar, and off it only as far as a wide end pushes it. */
@Composable
private fun GlassToolBar(
    modifier: Modifier,
    onBack: () -> Unit,
    trailing: (@Composable RowScope.() -> Unit)?,
    title: @Composable () -> Unit,
) {
    Layout(
        content = {
            Box { GlassBack(null, onBack) }
            Box { title() }
            Box { if (trailing != null) GlassBarGroup(null, content = trailing) }
        },
        modifier = modifier.fillMaxWidth(),
    ) { (back, name, end), constraints ->
        val width = constraints.maxWidth
        val gap = 8.dp.roundToPx()
        val loose = Constraints(maxWidth = width)
        val lead = back.measure(loose)
        val trail = end.measure(loose)
        val room = (width - lead.width - trail.width - gap * 2).coerceAtLeast(0)
        val text = name.measure(Constraints(maxWidth = room))
        val height = maxOf(lead.height, trail.height, text.height)
        layout(width, height) {
            lead.placeRelative(0, (height - lead.height) / 2)
            trail.placeRelative(width - trail.width, (height - trail.height) / 2)
            val first = lead.width + gap
            val x = ((width - text.width) / 2).coerceIn(first, first + room - text.width)
            text.placeRelative(x, (height - text.height) / 2)
        }
    }
}

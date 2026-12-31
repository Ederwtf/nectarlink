// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.home

import androidx.annotation.DrawableRes
import androidx.compose.foundation.BorderStroke
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.material3.Button
import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.FilledTonalButton
import androidx.compose.material3.FilledTonalIconButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButtonDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.Immutable
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.unit.dp
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Text
import androidx.compose.material3.ripple
import androidx.compose.ui.Alignment
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.style.Hyphens
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.sp
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.ui.icons.NectarIconSize
import app.nectarlink.android.ui.kit.UNAVAILABLE_ALPHA
import app.nectarlink.android.ui.kit.pressScale

/** How much a button on a card stands out. */
internal enum class TileLook { PRIMARY, TONAL, OUTLINED }

/** Something a card on Home does. */
@Immutable
internal data class HomeTile(
    val id: String,
    val label: String,
    @DrawableRes val icon: Int,
    val enabled: Boolean,
    val look: TileLook = TileLook.TONAL,
    val onClick: () -> Unit,
)

/** From this text size on, two buttons side by side leave no room for their words. */
private const val ONE_COLUMN_FONT_SCALE = 1.5f

/** How many buttons go in a row at [fontScale]. */
internal fun tileColumns(fontScale: Float): Int = if (fontScale >= ONE_COLUMN_FONT_SCALE) 1 else 2

/** A card's actions: buttons in two columns, or at Small a row of icons. */
@OptIn(ExperimentalLayoutApi::class)
@Composable
internal fun ActionTiles(tiles: List<HomeTile>, size: CardSize) {
    if (tiles.isEmpty()) return
    if (size == CardSize.S) {
        FlowRow(
            modifier = Modifier.fillMaxWidth(),
            horizontalArrangement = Arrangement.spacedBy(8.dp),
            verticalArrangement = Arrangement.spacedBy(8.dp),
        ) {
            tiles.forEach { TileIcon(it) }
        }
        return
    }
    val columns = tileColumns(LocalDensity.current.fontScale)
    val glass = LocalGlassTheme.current
    Column(modifier = Modifier.fillMaxWidth(), verticalArrangement = Arrangement.spacedBy(8.dp)) {
        tiles.chunked(columns).forEach { row ->
            Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                row.forEach {
                    if (glass) GlassTile(it, Modifier.weight(1f)) else TileButton(it, Modifier.weight(1f).heightIn(min = 46.dp))
                }
            }
        }
    }
}

@Composable
private fun TileButton(tile: HomeTile, modifier: Modifier) {
    val source = remember { MutableInteractionSource() }
    val label: @Composable () -> Unit = {
        Icon(painterResource(tile.icon), contentDescription = null, modifier = Modifier.size(NectarIconSize.Md))
        Spacer(Modifier.width(6.dp))
        ButtonLabel(tile.label)
    }
    when (tile.look) {
        TileLook.PRIMARY -> Button(
            onClick = tile.onClick,
            enabled = tile.enabled,
            contentPadding = CardButtonPadding,
            interactionSource = source,
            modifier = modifier.pressScale(source),
        ) { label() }
        TileLook.OUTLINED -> OutlinedButton(
            onClick = tile.onClick,
            enabled = tile.enabled,
            contentPadding = CardButtonPadding,
            interactionSource = source,
            modifier = modifier.pressScale(source),
        ) { label() }
        TileLook.TONAL -> FilledTonalButton(
            onClick = tile.onClick,
            enabled = tile.enabled,
            colors = ButtonDefaults.filledTonalButtonColors(
                containerColor = MaterialTheme.colorScheme.surfaceContainerHigh,
                contentColor = MaterialTheme.colorScheme.onSurface,
                // An outline, as the kit's own: one that can't be used never stands out more than one that can.
                disabledContainerColor = Color.Transparent,
                disabledContentColor = MaterialTheme.colorScheme.onSurface.copy(alpha = UNAVAILABLE_ALPHA),
            ),
            border = if (tile.enabled) null else BorderStroke(1.dp, MaterialTheme.colorScheme.outlineVariant),
            contentPadding = CardButtonPadding,
            interactionSource = source,
            modifier = modifier.pressScale(source),
        ) { label() }
    }
}

/**
 * A tile in Glass: its icon on a disc, then what it does. The one that matters most has its disc in
 * the accent, so there's one such on a card and the rest stay quiet.
 */
@Composable
private fun GlassTile(tile: HomeTile, modifier: Modifier) {
    val scheme = MaterialTheme.colorScheme
    val source = remember { MutableInteractionSource() }
    val primary = tile.look == TileLook.PRIMARY && tile.enabled
    Row(
        modifier
            .pressScale(source)
            .clip(RoundedCornerShape(18.dp))
            .drawBehind { drawRect(scheme.surfaceContainerHigh) }
            .clickable(interactionSource = source, indication = ripple(), enabled = tile.enabled, role = Role.Button, onClick = tile.onClick)
            .heightIn(min = 58.dp)
            .graphicsLayer { alpha = if (tile.enabled) 1f else UNAVAILABLE_ALPHA }
            .padding(horizontal = 10.dp, vertical = 8.dp),
        horizontalArrangement = Arrangement.spacedBy(9.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Box(
            Modifier.size(34.dp).drawBehind { drawCircle(if (primary) scheme.primary else scheme.surfaceContainer) },
            contentAlignment = Alignment.Center,
        ) {
            Icon(
                painterResource(tile.icon),
                contentDescription = null,
                tint = when {
                    primary -> scheme.onPrimary
                    tile.enabled -> scheme.primary
                    else -> scheme.onSurface
                },
                modifier = Modifier.size(NectarIconSize.Md),
            )
        }
        Text(
            tile.label,
            style = MaterialTheme.typography.titleSmall.copy(lineHeight = 18.sp, hyphens = Hyphens.Auto),
            color = scheme.onSurface,
            maxLines = 2,
            overflow = TextOverflow.Ellipsis,
            modifier = Modifier.weight(1f),
        )
    }
}

@Composable
private fun TileIcon(tile: HomeTile) {
    FilledTonalIconButton(
        onClick = tile.onClick,
        enabled = tile.enabled,
        colors = if (tile.look == TileLook.PRIMARY) {
            IconButtonDefaults.filledIconButtonColors(
                containerColor = MaterialTheme.colorScheme.primary,
                contentColor = MaterialTheme.colorScheme.onPrimary,
            )
        } else {
            IconButtonDefaults.filledTonalIconButtonColors(
                containerColor = MaterialTheme.colorScheme.surfaceContainerHigh,
                contentColor = if (LocalGlassTheme.current) MaterialTheme.colorScheme.primary else MaterialTheme.colorScheme.onSurface,
            )
        },
        modifier = Modifier.size(44.dp),
    ) {
        Icon(painterResource(tile.icon), contentDescription = tile.label, modifier = Modifier.size(NectarIconSize.Md))
    }
}

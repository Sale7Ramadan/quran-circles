import 'package:flutter/material.dart';

/// Keeps neighbouring actions equally tall, without cropping large Arabic text.
class TileGrid extends StatelessWidget {
  const TileGrid(this.tiles, {super.key});
  final List<Widget> tiles;

  @override
  Widget build(BuildContext context) => LayoutBuilder(
    builder: (context, constraints) {
      const gap = 12.0;
      final paired =
          constraints.maxWidth >= 268 &&
          MediaQuery.textScalerOf(context).scale(16) <= 23;
      final step = paired ? 2 : 1;
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          for (int i = 0; i < tiles.length; i += step)
            Padding(
              padding: const EdgeInsets.only(bottom: gap),
              child: paired && i + 1 < tiles.length
                  ? IntrinsicHeight(
                      child: Row(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          Expanded(child: tiles[i]),
                          const SizedBox(width: gap),
                          Expanded(child: tiles[i + 1]),
                        ],
                      ),
                    )
                  : tiles[i],
            ),
        ],
      );
    },
  );
}

(() => {
  const centerX = 800;
  const cell = 400 / 9;

  function centeredGrid(columns, rows, top) {
    const left = centerX - columns * cell / 2;
    const right = centerX + columns * cell / 2;
    const bottom = top + rows * cell;
    return [[left, top], [right, top], [right, bottom], [left, bottom]];
  }

  window.TRADE_SHARED_GRID = {
    width: 1600,
    height: 900,
    table: centeredGrid(9, 4, 380),
    storage: centeredGrid(12, 6, 1840 / 3),
    tableSideMargin: 40,
    storageSideMargin: 160 / 3,
    initial: {
      antler: ['table', 1, 1],
      armor: ['table', 5, 1],
      chest: ['storage', 2, 4]
    }
  };
})();

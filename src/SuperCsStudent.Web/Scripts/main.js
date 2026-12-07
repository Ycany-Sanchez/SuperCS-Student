import * as svg from "./svgVisualizer.js";
import * as blockly from "./blocklyInterop.js";
import * as charts from "./chartInterop.js";
import * as math from "./mathInterop.js";
import * as storage from "./storageInterop.js";
import * as toybox from "./toyboxMotion.js";

window.SuperCs = {
  svg,
  blockly,
  charts,
  math,
  storage,
  toybox
};

storage.initInfoTooltips();

export { svg, blockly, charts, math, storage, toybox };

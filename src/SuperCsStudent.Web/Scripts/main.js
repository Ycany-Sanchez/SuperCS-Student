import * as svg from "./svgVisualizer.js";
import * as blockly from "./blocklyInterop.js";
import * as charts from "./chartInterop.js";
import * as math from "./mathInterop.js";
import * as storage from "./storageInterop.js";
import * as toybox from "./toyboxMotion.js";
import * as auth from "./supabaseAuth.js";

window.SuperCs = {
  svg,
  blockly,
  charts,
  math,
  storage,
  toybox,
  auth
};

storage.initInfoTooltips();

export { svg, blockly, charts, math, storage, toybox, auth };

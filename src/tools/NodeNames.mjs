export function bilingualName(id, display) {
  const suffix = `（${id}）`;
  return display.endsWith(suffix) ? display : display + suffix;
}

// Use the original HTML to disambiguate translated homonyms. Text in paragraphs,
// parameter descriptions, retired nodes and command headings stays untouched.
export function localizeNodeHeadings(original, translated, nodes) {
  const rows = /(<tr\b[^>]*\bid="(entry-\d+)"[^>]*>\s*<th scope="row">)([^<]+)<\/th>/g;
  const labels = new Map([...original.matchAll(rows)].map(([, , key, name]) =>
    [key, name.replace(/[- ]/g, "")]));
  const title = id => nodes[id].DisplayName.replace(`（${id}）`, `<small class="node-id">（${id}）</small>`);
  const headings = /<h3 class="heading">([^<]+)<\/h3>/g;
  const sources = [...original.matchAll(headings)];
  let index = 0;
  const sections = new Map([["detailed changes", "详细变化"], ["modes", "模式"],
    ["interactive terrain assembly", "交互式地形组装"]]);
  const result = translated.replace(rows, (full, prefix, key) => {
    const id = labels.get(key);
    return Object.hasOwn(nodes, id) ? `${prefix}${title(id)}</th>` : full;
  }).replace(headings, full => {
    const [id, section] = sources[index++][1].split(" - ");
    return Object.hasOwn(nodes, id) && sections.has(section)
      ? `<h3 class="heading">${title(id)} · ${sections.get(section)}</h3>` : full;
  });
  if (index !== sources.length) throw Error("Guide heading structure changed");
  return result.replace("</style>", ".node-id{color:#aeb8c0;font-size:.9em;font-weight:400;display:inline-block;max-width:100%;overflow-wrap:anywhere}\n    </style>");
}

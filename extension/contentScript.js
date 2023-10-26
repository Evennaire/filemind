/// Record ///

// window.addEventListener('DOMContentLoaded', () => {
// });

/// 事件监听
document.addEventListener("click", record_action, true)
// document.addEventListener("select", record_action, true)
// document.addEventListener("focusin", record_action, true)
document.addEventListener("input", record_action, true)
document.addEventListener("keyup", record_action, true)
// todo: clipboard
document.addEventListener("copy", record_action, true)
document.addEventListener("paste", record_action, true)
document.addEventListener("cut", record_action, true)
//document.addEventListener("change", record_action, true)
//document.addEventListener("drag", record_action, true)
document.addEventListener("drop", record_action, true)
//document.addEventListener("dblclick", record_action, true)




// 为iframe添加事件监听
setTimeout(function() {
    add_listener_for_iframe()
}, 1000);

function add_listener_for_iframe() {
    var iframes = document.getElementsByTagName('iframe');
    console.log(iframes.length)
    for (var i = 0; i < iframes.length; i++) {
        console.log(iframes[i].contentWindow.document)
        iframes[i].contentWindow.document.addEventListener("click", record_action, true)
        // iframes[i].contentWindow.document.addEventListener("select", record_action, true)
        // iframes[i].contentWindow.document.addEventListener("focusin", record_action, true)
        iframes[i].contentWindow.document.addEventListener("input", record_action, true)
        iframes[i].contentWindow.document.addEventListener("copy", record_action, true)
        iframes[i].contentWindow.document.addEventListener("paste", record_action, true)
        iframes[i].contentWindow.document.addEventListener("cut", record_action, true)
        //iframes[i].contentWindow.document.addEventListener("change", record_action, true)
        //iframes[i].contentWindow.document.addEventListener("drag", record_action, true)
        iframes[i].contentWindow.document.addEventListener("drop", record_action, true)
        //iframes[i].contentWindow.document.addEventListener("dblclick", record_action, true)
    }
}




//获取选择文本事件
function highlightHandler(e) {
    // get the highlighted text
    var text = document.getSelection();
    // check if anything is actually highlighted
    if(text !== '') {
        // we've got a highlight, now do your stuff here
        doStuff(text);
    }
}


document.onmouseup = highlightHandler;

function doStuff(text) {
    // do something cool
}



/// 记录一个action
function record_action(e) {
  console.log("new action " + e.type + " value: " + e.target.value);
  type_from_chrome = e.type
  if (e.type === "keyup") {
    if (e.key === "Enter") {
      type_from_chrome = "enter"
    } else {
      return
    }
  }
  
	timestamp_ms = new Date().getTime()
	element_info = get_element_info(addressable_parent(e.target))
  focused_element_info = get_element_focused()

	var data = {}
	data["type_from_chrome"] = type_from_chrome
  data["data"] = e.target.value
	data["timestamp_ms"] = timestamp_ms
	data["element"] = element_info
  data["focused_element"] = focused_element_info

  if (e.target.value == null) {
    data["data"] = focused_element_info["text"]
  }

  if (e.type == "click") {
    data["x"] = e.screenX
    data["y"] = e.screenY
    data["relative_x"] = e.x
    data["relative_y"] = e.y

    var text = document.getSelection()
    if (text != "" && e.target.contains(text.anchorNode)) { // 改成选择事件
      data["text"] = text.toString()
      data["type_from_chrome"] = "selectText"
    }
  }



  if (e.type != "input") {
    dom_tree = get_dom()
    getDepth = function (obj) {
      var depth = 0;
      if (obj.children) {
          obj.children.forEach(function (d) {
              var tmpDepth = getDepth(d)
              if (tmpDepth > depth) {
                  depth = tmpDepth
              }
          })
      }
      return 1 + depth
    }
    console.log("depth of dom tree: " + getDepth(dom_tree))
    data["uitree"] = dom_tree
  }

  var message = {cmd:"AddEvent", data:data}
  console.log(message)
  
  try {
    chrome.runtime.sendMessage(
      {cmd: "send", message: message}, 
      
      function(response) {
        //console.log('收到来自后台的回复：' + response);
      }
    )
  } catch {
    console.log("ERROR! record event 事件发送失败")
  }
	
}


/// 获取元素信息
function get_element_info(element){
	var element_info = {}
	var nodeName = element.nodeName
	element_info["nodeName"] = nodeName
	var attributeNames = element.getAttributeNames()
	attributeNames.forEach(attributeName => {
		var attributeValue = element.getAttribute(attributeName)
		element_info[attributeName] = attributeValue
	})

  element_info["XPath"] = readXPath(element)

	//text = element.firstChild.nodeValue.trim() //element.textContent || element.innerText
  text = ""
  for (var i = 0; i < element.childNodes.length; ++i)
    if (element.childNodes[i].nodeType === Node.TEXT_NODE 
        || element.childNodes[i].nodeName.toLowerCase() === "em" 
        || element.childNodes[i].nodeName.toLowerCase() === "font")
      text += element.childNodes[i].textContent;

  /// 过滤冗余text
  if (nodeName == "BODY" || 
      nodeName == "HTML" ||
      nodeName == "STYLE" ||
      nodeName == "HEAD" ||
      nodeName == "SCRIPT") {
    text = ""
  }
  if (text.startsWith("<style")) {
    text = "";
  }
  if (text.length > 500) {
    text = text.substring(0, 500);
  }
	element_info["text"] = text

	var bbox = element.getBoundingClientRect() // 相对于浏览器的位置
	element_info["left"] = bbox.left
	element_info["right"] = bbox.right
	element_info["top"] = bbox.top
	element_info["bottom"] = bbox.bottom

	return element_info
}



/// 获取可以被定位的最深父元素
function addressable_parent(element) {
  return element
  // var tmp = element
  // do {
  //   if (tmp.id || tmp.href || tmp.) { // 只有有id或href属性的element可以被寻址
  //     return tmp
  //   }
  //   tmp = tmp.parentElement
  // } while (tmp)
  // if (!tmp) tmp = element
  // return tmp
}


function get_element_from_point(x, y) {
	var element = document.elementFromPoint(x, y);
	return get_element_info(element)
}

function get_element_focused() {
	var element = document.activeElement; 
	return get_element_info(element)
}

/// 获取整个界面DOM树
function get_dom() {
  t1 = new Date().getTime()
  var root = document.documentElement
  var dom_tree = {}
  get_dom_recursive(root, dom_tree)

  t_interval = new Date().getTime() - t1
  //console.log("===========get dom cost ms: " + t_interval)
  return dom_tree
}
  
function get_dom_recursive(root, dom_tree) {
  dom_tree["root_info"] = get_element_info(root)
  dom_tree["children"] = []
  var children = []

  var skipNodeNames = ["SCRIPT", "STYLE", "META", "LINK", "path", "TEMPLATE"]
  for (var i = 0; i < root.children.length; i++) {
    if (skipNodeNames.includes(root.children[i].nodeName)) continue;
    children.push(root.children[i])
  }

  // 针对iframe特别处理
  if (dom_tree["root_info"]["nodeName"] === "IFRAME") {
    try {
      children.push(root.contentWindow.document.documentElement)
    } catch {}
  }

  for (var i = 0; i < children.length; i++) {
    var child = children[i]

    var child_info = {}
    get_dom_recursive(child, child_info)
    dom_tree["children"].push(child_info)
  }
}




/// 获取元素XPath
function readXPath(element) {   
  count = 1
  result = ""
  
  while (true){
      count += 1
      if(count > 99) {
          break
      }
      if (element == document.body){
          result = '/html/body' + result
          break
      } else {
          tag_index = 0
          tmp = element.parentElement
          if (!tmp) break

          for(var i = 0; i < tmp.childElementCount; i++) {
              if (tmp.children[i].tagName == element.tagName){
                  tag_index += 1
              }
              if (element == tmp.children[i]){                    
                  result = "/" + element.tagName.toLowerCase() + "[" + String(tag_index) + "]" + result
                  break
              }
          }

          element = tmp
      }
  }

  return result
}






/// Replay ///

chrome.runtime.onMessage.addListener(
	function(request, sender, sendResponse)
	{
    console.log("content received:",request)
    if (request.type === "get") {
      if (request.cmd === 'getElementFromCursor') {
        //alert("getelementfromcursor " + request.x + " " + request.y);
        var element_info = get_element_from_point(request.x, request.y);
        console.log("left1: " + element_info.left)
        console.log(request.top_x)
        // 恢复全局位置
        element_info.left += request.top_x
        element_info.right += request.top_x
        element_info.top += request.top_y
        element_info.bottom += request.top_y
        console.log("left2: " + element_info.left)
        sendResponse(element_info)
      } else 
      if (request.cmd === 'getFocusedElement') {

      }



    } else if (request.type === "uitree") {

      dom_tree = get_dom()
      var data = {uitree: dom_tree, success: true}
      var res = {cmd: "UITreeDone", data: data, request: request}
      sendResponse(res)

    } else if (request.type === "automate") {/// replay
      // wait until loaded


      // console.log(document.readyState)
      // while (document.readyState != "complete") {
      //   // sleep
      //   setTimeout(function(){console.log(document.readyState)}, 100)
      // }


      if (request.op === "Click") {
        retryCount = 0;
        findElement(request.param.element[0].origin_info.root_info,
          function(element) {

            var success = false
            var element_info = null
            if (element != null) {
              element_info = get_element_info(element)
              //var savedTabIndex = element.getAttribute('tabindex')
              element.setAttribute('tabindex', '1')
              element.focus()
              //element.setAttribute('tabindex', savedTabIndex)

              element.click()
              // console.log(element["style"])

              // var parent = element
              // while (parent != null) {
              //   console.log(parent)
              //   console.log(parent["style"])
              //   parent = parent.parentElement
              // }

              // var clickEvent  = document.createEvent ('MouseEvents');
              // clickEvent.initEvent ('click', true, true);
              // element.dispatchEvent (clickEvent);
              
              

              success = true
              
            }

            var data = {op: request.op, success: success, new_element: element_info, new_top_window: request.new_top_window}
            var res = {cmd: "AutomateDone", data: data, request: request}
            sendResponse(res)
            
          }
        )
        

      // } else if (request.op === "DoubleClick") {
      //   retryCount = 0;
      //   findElement(request.param.element[0].origin_info.root_info,
      //     function(element) {

      //       var success = false
      //       if (element != null) {
      //         //var savedTabIndex = element.getAttribute('tabindex')
      //         // element.setAttribute('tabindex', '1')
      //         // element.focus()
      //         //element.setAttribute('tabindex', savedTabIndex)
      //         var clickEvent  = document.createEvent ('MouseEvents');
      //         clickEvent.initEvent ('dblclick', true, true);
      //         element.dispatchEvent (clickEvent);
    
      //         success = true
              
      //       }
      //       var data = {op: request.op, success: success}
      //       var res = {cmd: "AutomateDone", data: data, request: request}
      //       sendResponse(res)

      //     }
      //   )
        
        

      } else if (request.op === "TextInput") {
        retryCount = 0;
        findElement(request.param.element[0].origin_info.root_info,
          function(element) {
            console.log(" text input callback")
            var success = false
            var element_info = null
            if (element != null) {
              console.log("element found")
              element_info = get_element_info(element)
              element.value = String(request.param.text)
              element.dispatchEvent(new Event("input", {bubbles: true, cancelable: false, composed: true}))
              element.textContent = request.param.text
              success = true
              
            }
            var data = {op: request.op, success: success, new_element: element_info, new_top_window: request.new_top_window}
            var res = {cmd: "AutomateDone", data: data, request: request}
            sendResponse(res)

          }
        )

      } else if (request.op === "Paste") {
        retryCount = 0;
        findElement(request.param.element[0].origin_info.root_info,
          function(element) {
            console.log("=====> paste event find element end")
            var success = false
            var element_info = null
            if (element != null) {
              element_info = get_element_info(element)
              element.value = ""
              element.dispatchEvent(new Event("input", {bubbles: true, cancelable: false, composed: true}))

              //element.textContent = ''; // todo: dangerous
              
              element.click()
              document.execCommand('paste')
              success = true
              
            }
            var data = {op: request.op, success: success, new_element: element_info, new_top_window: request.new_top_window}
            var res = {cmd: "AutomateDone", data: data, request: request}
            sendResponse(res)

          }
        )

      } else if (request.op === "Copy") {
        console.log("copy copied ")
        document.execCommand("copy");
        success = true
        var data = {op: request.op, success: success, new_element: null, new_top_window: request.new_top_window}
        var res = {cmd: "AutomateDone", data: data, request: request}
        console.log("copy done")
        sendResponse(res)

      } else if (request.op === "SelectText") {
        retryCount = 0;
        findElement(request.param.element[0].origin_info.root_info,
          function(element) {

            var success = false
            var element_info = element_info
            if (element != null) {
              element_info = get_element_info(element)

              var text = ""//request.param.text
              console.log("!!!!!!!!!!!try select text " + text)
              element.focus()
              if (window.getSelection) {
                var selection = window.getSelection();
                var elementText = element.textContent;
                console.log("elementext: "+ elementText)
                if (text != "" && elementText.includes(text)) {
                  console.log("include")
                  var startIndex = elementText.indexOf(text);
                  var endIndex = startIndex + text.length;


                  var range = document.createRange();

                  range.selectNodeContents(element);
                  
                  
                  var currentNode = element.firstChild;
                  var accumulatedLength = 0;
                  var foundStartNode = false;
                  while (currentNode) {
                    if (currentNode.nodeType === Node.TEXT_NODE) {
                      var nodeLength = currentNode.length;
            
                      if (!foundStartNode && startIndex < accumulatedLength + nodeLength) {
                        var startOffset = startIndex - accumulatedLength;
                        range.setStart(currentNode, startOffset);
                        foundStartNode = true;
                      }
            
                      if (foundStartNode && endIndex <= accumulatedLength + nodeLength) {
                        var endOffset = endIndex - accumulatedLength;
                        range.setEnd(currentNode, endOffset);
                        break;
                      }
            
                      accumulatedLength += nodeLength;
                    }
            
                    currentNode = currentNode.nextSibling;
                  }
                  console.log(range)
                  selection.removeAllRanges();
                  selection.addRange(range);
                } else {
                  console.log("select all")
                  selection.selectAllChildren(element);
                  //element.focus()
                }
                
            
                success = true;
              }
              console.log("test")
            }
            console.log("packaging data")
            var data = {op: request.op, success: success, new_element: element_info, new_top_window: request.new_top_window}
            console.log("data: " + data)
            var res = {cmd: "AutomateDone", data: data, request: request}
            console.log("scrpt sent : " + res)
            sendResponse(res)

          }
        )
      }
      
    }

    // 返回 true 表示异步发送响应
    return true

	}
);



// 查找元素
var maxRetryCount = 10; // 最大重试次数
var retryCount = 0; // 当前重试次数

function findElement(element_info, callback) {
  if (element_info === undefined) {
    callback(null);
    return;
  }
  // 找元素
  var element = null
  console.log("find element: try find " + retryCount)

  if (element_info.id) {
    console.log("try find by id")
    element = document.getElementById(element_info.id)
  } 
  if (element === null && element_info.XPath) {
    console.log("try find by xpath" + element_info.XPath)
    element = document.evaluate(element_info.XPath,document).iterateNext()
    if (element === null) {
      console.log("by xpath failed")
      console.log(document)
    }
  }
  if (element === null && element_info.href) {
    console.log("try find by href")
    var query = "a[href='"+ element_info.href + "']"
    var els = document.querySelectorAll(query);
    if (els.length > 0) element = els[0]
  }

  if (element === null) {
    // 尝试在iframe里找元素
    const iframes = document.querySelectorAll('iframe');

    for (const iframe of iframes) {

      try {
        const iframeDocument = iframe.contentDocument || iframe.contentWindow.document;
        if (element_info.id) {
          const iframeElement = iframeDocument.getElementById(element_info.id);
          if (iframeElement) {
              element = iframeElement;
              break;
          }
        } 
        if (element === null && element_info.XPath) {
          // iframe里xpath需要加上html前缀
          const xpathResult = iframeDocument.evaluate("/html" + element_info.XPath, iframeDocument).iterateNext();
          if (xpathResult) {
              element = xpathResult;
              break;
          }
        } 
        if (element === null && element_info.href) {
          var query = "a[href='"+ element_info.href + "']"
          var els = iframeDocument.querySelectorAll(query);
          if (els.length > 0) element = els[0]
        }
      } catch {}
      
      
      
      
    }
  }


  if (element) {
    // 找到元素，返回元素对象
    console.log("found element ", element)
    callback(element);
  } else {
    if (retryCount < maxRetryCount) {
      // 元素未找到，继续重试
      retryCount++;
      console.log("retry...")
      setTimeout(function() {
        findElement(element_info, callback);
      }, 1000); // 1秒后重试
    } else {
      // 达到最大重试次数，停止重试
      console.log("超过最大重试次数，停止寻找");
      callback(null);
    }
  }
}



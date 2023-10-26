/// 记录当前所有tab
var tabStore = {};         // <-- Collection of tabs
chrome.tabs.onUpdated.addListener(function(tabId, changeInfo, tab) {
    tabStore[tabId] = tab;
    update_current_tab()
});

/// 初始化tabStore
chrome.tabs.query({}, function(tabs) {
    for (var i = 0; i < tabs.length; i++) {
        tabStore[tabs[i].id] = tabs[i]
    }
})

/// 获取当前打开的所有tab
function get_all_tabs() {
    const tabs_info = []
    //遍历字典tabStore
    for (var id in tabStore) {
        var tab_info = {}
        tab_info["tab_id"] = id
        tab_info["tab_url"] = tabStore[id].url
        tab_info["tab_title"] = tabStore[id].title
        tabs_info.push(tab_info)
    }
    return tabs_info
}

/// 记录当前tab
is_updating = false;
current_tab = {"id":0, "url":"", "title":""}
function update_current_tab() {
    is_updating = true;
    chrome.windows.getCurrent(w => {
        chrome.tabs.query({active: true, windowId: w.id}, function(tabs) {
            current_tab = tabs[0]
            //console.log("==============> current updated!", current_tab)
            is_updating = false;
        })
    })
}
// 初始化current_tab
update_current_tab()

// 获取当前tab信息
function get_current_tab() {
    var tab_id = current_tab.id
    var tab_url = current_tab.url
    var tab_title = current_tab.title
    return {"tab_id": tab_id, "tab_url": tab_url, "tab_title": tab_title}
}









/// newTab
chrome.tabs.onCreated.addListener(function(tab) {
    timestamp_ms = new Date().getTime()
    //console.log('new tab ' + timestamp_ms + " " +  tab.id + " " + tab.url + " " + tab.title + " " + tab.pendingUrl)
    if ((tab.pendingUrl) == 'chrome://newtab/') {
        var data = {}
        data["type_from_chrome"] = "newTab"
        data["timestamp_ms"] = timestamp_ms
        data["context"] = get_all_tabs()
        data["top_tab"] = get_current_tab()
        data["tab_id"] = tab.id
        data["tab_url"] = tab.pendingUrl
        data["tab_title"] = tab.title
        send({cmd:"AddEvent", data:data})
    }
    update_current_tab()
    //console.log('new tab ' + tab.id + " " + tab.url + " " + tab.title)
});

/// updateTab
chrome.webNavigation.onCommitted.addListener(function(details) {
    timestamp_ms = new Date().getTime()
    //console.log("navigation " + details.transitionType)
    if (details.transitionType == "auto_bookmark" ||
        details.transitionType == "generated" ||
        (details.transitionType == "typed" && details.url != "chrome://new-tab-page/"))
    {
        var data = {}
        data["type_from_chrome"] = "updateTab"
        data["timestamp_ms"] = timestamp_ms
        data["context"] = get_all_tabs()
        data["top_tab"] = get_current_tab()
        data["tab_id"] = details.tabId
        data["tab_url"] = details.url
        send({cmd:"AddEvent", data:data})

        //console.log("++++++++++++++++++++++ navigation " + timestamp_ms + " " + details.transitionType + details.url)
        update_current_tab()
    }
})

/// closeTab
chrome.tabs.onRemoved.addListener(function(tabId, removeInfo) {
    timestamp_ms = new Date().getTime()

    var url = ""
    var title = ""
    if (tabId in tabStore) {
        url = tabStore[tabId].url
        title = tabStore[tabId].title
    }

    var data = {}
    data["type_from_chrome"] = "closeTab"
    data["timestamp_ms"] = timestamp_ms
    data["context"] = get_all_tabs()
    data["top_tab"] = get_current_tab()
    data["tab_id"] = tabId
    data["tab_url"] = url
    data["tab_title"] = title
    send({cmd:"AddEvent", data:data})

    update_current_tab()
    delete tabStore[tabId];
    //console.log('close tab ' + tabId)
});


/// switchTab
// chrome.tabs.onActivated.addListener(function(activeInfo) {
//     chrome.tabs.get(activeInfo.tabId, function(tab) {
//         if (tab.status === 'complete') {
//             console.log("switchtab")
//             timestamp_ms = new Date().getTime()
        
//             var tabId = activeInfo.tabId
//             var url = ""
//             var title = ""
//             if (tabId in tabStore) {
//                 url = tabStore[tabId].url
//                 title = tabStore[tabId].title
//             }
        
//             var data = {}
//             data["type_from_chrome"] = "switchTab"
//             data["timestamp_ms"] = timestamp_ms
//             data["context"] = get_all_tabs()
//             data["top_tab"] = get_current_tab()
//             data["tab_id"] = tabId
//             data["tab_url"] = url
//             data["tab_title"] = title
//             send({cmd:"AddEvent", data:data})
//             update_current_tab()
//         }
//       });
// });



/// websocket to local backend


// var connection = new WebSocket('ws://127.0.0.1:50000');
// connection.onopen = function(){
//     console.log("connected!")
//     console.log("ready state: "+ connection.readyState)
//     console.log(connection.url);
//     console.log(connection.protocol);
// }
// connection.onmessage = function(result){
//     console.log("!!!!!!!!!!!!!!!!!!!!!!!!!!receive: " + result.data);
//     receive(result.data)
// }
// connection.onerror = function(error){
//     console.log(error)
// };
// connection.onclose = function() {
// }

var enabled = true

var url = 'ws://127.0.0.1:50000'

var timeConnect = 0;
var connection = webSocketInit(url);

function webSocketInit(service) {
    var ws = new WebSocket(service);
    ws.onopen = function () {
        console.log("Connected!");
    };
    ws.onmessage = function (result) {
        console.log("!!!!!!!!!!!!!!!!!!!!!!!!!!receive: ", result.data);
        receive(result.data, send)
    };
    ws.onerror = function(error){
        console.log("ws ERROR! " +error)
    };
    ws.onclose = function () {
        console.log('ws Closed!');
        reconnect(service);
    };
    return ws;
}

function reconnect(service) {
    // lockReconnect加锁，防止onclose、onerror两次重连
    timeConnect++;
    console.log("第" + timeConnect + "次重连");
    // 进行重连
    setTimeout(function () {
        connection = webSocketInit(service);
    }, 1000);

}

function send(data) {
    //console.log("ready state: "+ connection.readyState)
    if (enabled) {
        if (connection.readyState != 1) {
        } else {
            console.log("sent binary ", data)
            const encoder = new TextEncoder();
            const encodedData = encoder.encode(JSON.stringify(data));
            connection.send(encodedData);
        }
    }
}




// cnt = 0
// function send(data) {
//     console.log("ready state: "+ connection.readyState)
//     if (connection.readyState > 1) {
//         console.log("reconnect "+ connection.readyState)
//         connection.
//         connection = new WebSocket('ws://127.0.0.1:50000');
//         cnt = 0
//     }

//     waitForSocketConnection(connection, function(){
//         console.log("send " + data)
//         connection.send(JSON.stringify(data));
//     });
// }

// function waitForSocketConnection(socket, callback) {
//     cnt++
//     if (cnt > 100) return
//     setTimeout(
//         function () {
//             if (socket.readyState === 1) {
//                 console.log("Connection is made")
//                 cnt = 0
//                 if (callback != null){
//                     callback();
//                 }
//             } else {
//                 console.log("wait for connection...")
//                 waitForSocketConnection(socket, callback);
//             }

//         }, 5);
// }


function wait(ms) {
    return new Promise((resolve, reject) => {
        setTimeout(() => 
            {
                console.log("waiting ..");
                resolve(ms)
            },
            ms
        )
    })
}  









// automating
var automate_request = null

var automate_time_window = false
var page_refresh_status = "none"

/// 维护tab content加载状态
var readyState = "complete"
chrome.tabs.onUpdated.addListener(function (tabId , info) {
    if (info.status) {
        readyState = info.status
        console.log("status changed to " + readyState + " from tab " + tabId)
    }
    
    if (automate_time_window === true) {
        if (info.status === "loading") {// 网页开始加载
            page_refresh_status = "loading";
          }
          else if (info.status === "complete") {// 网页加载完成
            page_refresh_status = "complete";
          }
    }
});


chrome.tabs.onActivated.addListener(function(activeInfo) {
    update_current_tab()
    
    if (automate_time_window === true) {
        page_refresh_status = "changed"
    }

    chrome.tabs.get(activeInfo.tabId, function(tab) {
        console.log("web activated " + activeInfo.tabId + " status: " + tab.status)
        readyState = tab.status
    });

    
    
});

var resend_cnt = 0

async function automate_callback(response) {// response: {cmd: "AutomateDone", data: {op:"click", success:true}, request: {}}
    automate_time_window = false
    console.log('来自content的回复：', response);
    // 如果网页刷新或新开了一个网页
    if ((response === undefined)) { // 其实返回值是undefined已经可以说明在automate的时候网页刷新了
        console.log("网页已刷新，重发消息")
        resend_cnt += 1
        if (resend_cnt > 10) {
            console.log("超过重发次数，停止")
            var data = {op: "Fail", success: false, new_element: null, new_top_window: null}
            var res = {cmd: "AutomateDone", data: data}
            send(res)
            return true
        }
        await wait(1000);
        // 等待网页加载完成
        while (readyState != 'complete') {
            await wait(500);
        }
        page_refresh_status = "none"
        automate_time_window = true
        sendMessageToContentScript(automate_request, automate_callback)
    } else {
        send(response)
    }
    return true
}

async function uitree_callback(response) {// response: {cmd: "AutomateDone", data: {op:"click", success:true}, request: {}}
    automate_time_window = false
    console.log('来自content的回复：',response);
    // 如果网页刷新或新开了一个网页
    if ( (response === undefined)) { // 其实返回值是undefined已经可以说明在automate的时候网页刷新了
        console.log("网页已刷新，重发消息")
        resend_cnt += 1
        if (resend_cnt > 10) {
            console.log("超过重发次数，停止")
            var data = {uitree: null, success: false}
            var res = {cmd: "UITreeDone", data: data}
            sendResponse(res)
            return true
        }
        await wait(1000);
        // 等待网页加载完成
        while (readyState != 'complete') {
            await wait(500);
        }
        page_refresh_status = "none"
        automate_time_window = true
        sendMessageToContentScript(automate_request, uitree_callback)
    } else {
        send(response)
    }
    return true
}


// request: {type: "automate", op: "Click", param: {}}
async function receive(data, callback_send){
    //console.log(data)
    var request = JSON.parse(data);
    console.log("!!!!!!!!!!!! BackGround received: ", request)
    if (request.type === 'get') {
        sendMessageToContentScript(
            request,
            
            function (response) {
                console.log('来自content的回复：'+JSON.stringify(response));
                callback_send(response)
            }
        );
    } else if (request.type === 'automate') {
        if (request.op === "Click" || 
            request.op === "TextInput" ||
            request.op === "Copy" ||
            request.op === "Paste" ||
            //request.op === "Cut" ||
            //request.op === "DoubleClick" ||
            request.op === "SelectText") {

            // 切换 top_tab
            if (request.top_window && request.top_window.top_tab) {
                // 只有第一次切换到chrome和有same window依赖时才切换top_tab
                console.log(request.top_window.top_tab)
                var current_top_tab = get_current_tab();
                // 检查当前url和title是否一致
                console.log("current ", current_top_tab)
                if (current_top_tab.tab_url === request.top_window.top_tab.tab_url || current_top_tab.tab_title === request.top_window.top_tab.tab_title) {
                    // 一致，不改动原有top_window
                    console.log("already in tab")
                    request.new_top_window = request.top_window
                } else {
                    // 如果不一致，检查在已有标签页中是否有url
                    var found = false;
                    var all_tabs = get_all_tabs()
                    for (var i = 0; i < all_tabs.length; i++) {
                        if (all_tabs[i].tab_url === request.top_window.top_tab.tab_url) {
                            // 如果找到匹配的url，切换到该标签页
                            chrome.tabs.update(parseInt(all_tabs[i].tab_id, 10), { active: true }, update_current_tab);
                            console.log("switched to existing tab")
                            found = true;

                            // 获取新的tab信息
                            request.new_top_window = request.top_window
                            request.new_top_window.top_tab = all_tabs[i];
                            break;
                        }
                    }
                    if (found === false) {
                        // 没有则新建tab，切换到url
                        chrome.tabs.create({url: request.top_window.top_tab.tab_url})
                        await wait(500);
                        update_current_tab();
                        console.log("new tab with " + request.top_window.top_tab.tab_url)

                        // 获取新的tab信息
                        request.new_top_window = request.top_window
                        request.new_top_window.top_tab = get_current_tab();
                    }
                    
                }
            } else {
                request.new_top_window = {process_name: "Chrome", title: "", "top_tab": get_current_tab()};
            }

            console.log("try automate, sending to content... " + readyState)

            while (readyState != 'complete' && is_updating) {
                console.log("wating for content script ready... " + readyState)
                await wait(500);
            }
            console.log("send to content..")
            resend_cnt = 0
            page_refresh_status = "none"
            automate_time_window = true
            automate_request = request
            sendMessageToContentScript(request, automate_callback)

        } else {
            if (request.op === "NewTab") {
                chrome.tabs.create({url: "https://baidu.com"})
                await wait(200);
            } else if (request.op === "UpdateTab") {
                chrome.tabs.update({url: request.param.url, highlighted: false},)
                await wait(200);
            } else if (request.op === "CloseTab") {
                chrome.tabs.query({ active: true, currentWindow: true }, function(tabs) {  
                    chrome.tabs.remove(tabs[0].id);   
                });
                await wait(200);
            } else {

            }

            var data = {op: request.op, success: true, new_element: null, new_top_window: null}
            var response = {cmd: "AutomateDone", data: data}
            callback_send(response)
        }

    } else if (request.type === 'uitree') {
        console.log("try get uitree, sending to content... " + readyState)
        await wait(1000);
        while (readyState != 'complete') {
            console.log("wating for content script ready... " + readyState)
            await wait(500);
        }
        console.log("send to content..")
        resend_cnt = 0
        page_refresh_status = "none"
        automate_time_window = true
        automate_request = request
        sendMessageToContentScript(request, uitree_callback)

    } else if (request.type === 'start') {
        enabled = true;
    } else if (request.type === 'stop') {
        enabled = false;
    }
    
}






/// communicat with content script

// send
function sendMessageToContentScript(message, callback) {
    chrome.windows.getCurrent(w => {
        chrome.tabs.query({active: true, windowId: w.id}, function(tabs) {
            console.log("tabs: ", tabs)
            var valid_id = -1
            for (const tab of tabs) {
                if ("id" in tab) {
                  console.log("valid tab: ", tab);
                  valid_id = tab.id;
                  break;
                }
            }
    
            if (valid_id === -1) {
                //callback(undefined)
                console.log("error: tabs is empty!")
                
            } else {
                chrome.tabs.sendMessage(valid_id, message, function(response) {
                    if(callback) callback(response);
                });
            }
            
        });
    });
	
}




// receive
chrome.runtime.onMessage.addListener(function(request, sender, sendResponse) {
	//console.log(request, sender, sendResponse);
	sendResponse('我是后台，我已收到你的消息：' + JSON.stringify(request));
    if (request.cmd == "send") {
        
        capture = null
        chrome.tabs.captureVisibleTab(null, {}, function (image) {
            // 加入截图
            capture = image
            //console.log("captured" + image)
            //saveScreenshot(image)
            request.message.data["capture"] = capture

            // 加入当前tab的信息
            request.message.data["top_tab"] = get_current_tab()
            
            // 加入当前context
            request.message.data["context"] = get_all_tabs()

            send(request.message)
            
        });
        
    }
});


            



function saveScreenshot(data) {
    var image = new Image();
    image.onload = function() {
        var canvas = document.createElement('canvas');
        canvas.width = image.width;
        canvas.height = image.height;
        var context = canvas.getContext("2d");
        context.drawImage(image, 0, 0);
        console.log("download image")
        // save the image
        var link = document.createElement('a');
        link.download = "download.png";
        link.href = canvas.toDataURL();
        link.click();
    };
    image.src = data
  }
  
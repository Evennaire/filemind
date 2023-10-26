
var bg = chrome.extension.getBackgroundPage();

// var listener = "http://localhost:60024/";

// function getCommand(){
//     var postData = { 
//         "action": "getCommand" 
//     };
//     console.log("postData!");
//     $.post( listener, postData, function(response){
//         //Parse response and do whatever c# wants
//     });
// }

// function send(data){
//     var postData = {
//         "action" : "send",
//         "data": data
//     };
//     console.log("postData " + data);
//     $.post(listener, postData);
// }

function send2content(data) {
	sendMessageToContentScript(
		{ type: data },
		function(response) {
			alert(response.results);
		}
	);
}

function run() {
	//send("test");
	var file = chrome.runtime.getURL('rpa/reservation.json');
	$.getJSON(file, function(data) {
		// alert(data)
		execute_script(data)
	})
}

function execute_action(request) {
	return new Promise(function(resolve, reject) {
		bg.receive(JSON.stringify(request), function(response) {
			resolve(response)
		})
	})
}


async function execute_script(rpa) {
	// for each json object in rpa json list
	for (var i = 0; i < rpa.length; i++) {
		var action = rpa[i]
		//request: {type: "automate", op: "Click", param: {}}
		var request = {type: "automate", op: action.type, param: action.param}
		var response = await execute_action(request)
		// alert(response)

		// response = {cmd: "AutomateDone", data: {op: "Click", success: true}}
		// 执行失败则停止
		console.log(response)
		if (response.data.success === false) {
			break
		} else {
		}
		// send2content(request)
	}
}


document.addEventListener('DOMContentLoaded', 
	function(event) {
		// popup页面功能初始化

		var file_input = document.getElementById('file_input')
		file_input.onchange = function() {
			var file = file_input.files[0]
			// var reader = new FileReader()
			// reader.onload = function() {
			// 	var data = reader.result
			// }
			// reader.readAsText(file)
			send2content(file.name)
		}

		var btn = document.getElementById("btn_visitor_reservation")
		btn.onclick = run
	}
);



function getCurrentTabId(callback)
{
	chrome.tabs.query({active: true, currentWindow: true}, function(tabs)
	{
		if(callback) callback(tabs.length ? tabs[0].id: null);
	});
}
function sendMessageToContentScript(message, callback)
{
	getCurrentTabId((tabId) =>
		{
			chrome.tabs.sendMessage(tabId, message, function(response)
			{
				if(callback) callback(response);
			});
		}
	);
}
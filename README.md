# 部署

## 不同系统下的默认配置文件夹

| 操作系统 | 默认配置文件夹               | 说明 |
| -------- | ---------------------------- | ---- |
| Windows  | C:\ProgramData\Sirloin| |
| Linux    | /etc/sirloin          | |

### 生成密钥文件

```bash
# 生成私钥
openssl genrsa -out private.pem 2048

# 生成公钥
openssl rsa -in private.pem -pubout -out public.pem

openssl pkcs8 -topk8 -inform PEM -outform PEM -nocrypt -in private.pem -out private_pkcs8.pem
```

### 编辑配置文件
在默认配置文件夹下创建 `appsettings.secrets.json` 文件，内容如下：
```json
{
	"EmailSender": {
		"SmtpHost": "",
		"SmtpPort": 80,
		"EnableSsl": false,
		"SmtpUsername": "",
		"SmtpPassword": "******",
		"SenderName": "排班助手App"
	},
	"ConnectionStrings": {
		"Sirloin": ""
	},
	"Redis": {
		"Configuration": ""
	},
	"Admin": {
		"EmailAddress": "",
		"PasswordStringFormat": ""
	}
}
```

## .NET 10

[Development and upgrade guide](docs/dotnet-10-upgrade.md)

[Local development with MySQL and Redis](docs/local-development.md)

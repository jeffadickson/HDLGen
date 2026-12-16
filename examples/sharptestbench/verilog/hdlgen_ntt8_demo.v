`timescale 1ns/1ps
module hdlgen_ntt8_demo (input wire clk, input wire rst, input wire start,
    input wire [15:0] in_0,
    input wire [15:0] in_1,
    input wire [15:0] in_2,
    input wire [15:0] in_3,
    input wire [15:0] in_4,
    input wire [15:0] in_5,
    input wire [15:0] in_6,
    input wire [15:0] in_7,
    output reg done,
    output wire [15:0] out_0,
    output wire [15:0] out_1,
    output wire [15:0] out_2,
    output wire [15:0] out_3,
    output wire [15:0] out_4,
    output wire [15:0] out_5,
    output wire [15:0] out_6,
    output wire [15:0] out_7
);
    reg [15:0] buf_mem [0:7]; reg busy; reg [3:0] stage;
    reg [31:0] u_v, t_v; integer idx;
    assign out_0 = buf_mem[0];
    assign out_1 = buf_mem[1];
    assign out_2 = buf_mem[2];
    assign out_3 = buf_mem[3];
    assign out_4 = buf_mem[4];
    assign out_5 = buf_mem[5];
    assign out_6 = buf_mem[6];
    assign out_7 = buf_mem[7];
    always @(posedge clk) begin
        if (rst) begin done <= 0; busy <= 0; stage <= 0; for (idx=0; idx<8; idx=idx+1) buf_mem[idx] <= 0; end
        else begin done <= 0;
            if (!busy && start) begin
                buf_mem[0] <= in_0 % 257;
                buf_mem[1] <= in_4 % 257;
                buf_mem[2] <= in_2 % 257;
                buf_mem[3] <= in_6 % 257;
                buf_mem[4] <= in_1 % 257;
                buf_mem[5] <= in_5 % 257;
                buf_mem[6] <= in_3 % 257;
                buf_mem[7] <= in_7 % 257;
                busy <= 1; stage <= 0;
            end else if (busy) begin case (stage)
                4'd0: begin
                    u_v = buf_mem[0]; t_v = (buf_mem[1] * 1) % 257;
                    buf_mem[0] <= (u_v + t_v) % 257;
                    buf_mem[1] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[2]; t_v = (buf_mem[3] * 1) % 257;
                    buf_mem[2] <= (u_v + t_v) % 257;
                    buf_mem[3] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[4]; t_v = (buf_mem[5] * 1) % 257;
                    buf_mem[4] <= (u_v + t_v) % 257;
                    buf_mem[5] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[6]; t_v = (buf_mem[7] * 1) % 257;
                    buf_mem[6] <= (u_v + t_v) % 257;
                    buf_mem[7] <= (u_v + 257 - t_v) % 257;
                    stage <= 4'd1;
                end
                4'd1: begin
                    u_v = buf_mem[0]; t_v = (buf_mem[2] * 1) % 257;
                    buf_mem[0] <= (u_v + t_v) % 257;
                    buf_mem[2] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[1]; t_v = (buf_mem[3] * 16) % 257;
                    buf_mem[1] <= (u_v + t_v) % 257;
                    buf_mem[3] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[4]; t_v = (buf_mem[6] * 1) % 257;
                    buf_mem[4] <= (u_v + t_v) % 257;
                    buf_mem[6] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[5]; t_v = (buf_mem[7] * 16) % 257;
                    buf_mem[5] <= (u_v + t_v) % 257;
                    buf_mem[7] <= (u_v + 257 - t_v) % 257;
                    stage <= 4'd2;
                end
                4'd2: begin
                    u_v = buf_mem[0]; t_v = (buf_mem[4] * 1) % 257;
                    buf_mem[0] <= (u_v + t_v) % 257;
                    buf_mem[4] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[1]; t_v = (buf_mem[5] * 4) % 257;
                    buf_mem[1] <= (u_v + t_v) % 257;
                    buf_mem[5] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[2]; t_v = (buf_mem[6] * 16) % 257;
                    buf_mem[2] <= (u_v + t_v) % 257;
                    buf_mem[6] <= (u_v + 257 - t_v) % 257;
                    u_v = buf_mem[3]; t_v = (buf_mem[7] * 64) % 257;
                    buf_mem[3] <= (u_v + t_v) % 257;
                    buf_mem[7] <= (u_v + 257 - t_v) % 257;
                    busy <= 0; done <= 1;
                end
                default: busy <= 0; endcase end
        end
    end
endmodule
